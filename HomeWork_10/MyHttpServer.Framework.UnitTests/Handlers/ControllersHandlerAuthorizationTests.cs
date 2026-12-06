using System.Reflection;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Handlers;

namespace MyHttpServer.Framework.UnitTests.Handlers;

[TestClass]
public sealed class ControllersHandlerAuthorizationTests
{
    private sealed class StubSessionService : IUserSessionService
    {
        private readonly HashSet<string> _sessions = new();

        public string CreateSession(int userId)
        {
            string sessionId = Guid.NewGuid().ToString("N");
            _sessions.Add(sessionId);

            return sessionId;
        }

        public int? GetUserId(string? sessionId)
        {
            return sessionId is not null &&
                   _sessions.Contains(sessionId)
                ? 1
                : null;
        }

        public void RemoveSession(string? sessionId)
        {
            if (sessionId is not null)
            {
                _sessions.Remove(sessionId);
            }
        }
    }

    private sealed class PlainController
    {
        public void Open()
        {
        }
    }

    private sealed class SecuredController
    {
        [Authorize]
        public void Secret()
        {
        }
    }

    [Authorize]
    private sealed class SecuredClassController
    {
        public void Secret()
        {
        }
    }

    private static MethodInfo FindIsAuthorized()
    {
        return typeof(ControllersHandler)
            .GetMethods(
                BindingFlags.NonPublic | BindingFlags.Instance)
            .Single(method =>
                method.Name == "IsAuthorized" &&
                method.GetParameters() is
                    [{ ParameterType: { } first }, ..] &&
                first == typeof(string));
    }

    private static bool InvokeIsAuthorized(
        ControllersHandler handler,
        string? sessionId,
        Type controllerType,
        string methodName)
    {
        MethodInfo action = controllerType
            .GetMethod(methodName)!;

        object? result = FindIsAuthorized().Invoke(
            handler,
            [sessionId, controllerType, action]);

        return (bool)result!;
    }

    [TestMethod]
    public void IsAuthorized_NoAuthorizeAttribute_Allows()
    {
        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            new StubSessionService());

        bool allowed = InvokeIsAuthorized(
            handler,
            null,
            typeof(PlainController),
            nameof(PlainController.Open));

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public void IsAuthorized_ActiveSession_Allows()
    {
        var sessionService = new StubSessionService();
        string sessionId = sessionService.CreateSession(1);

        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            sessionService);

        bool allowed = InvokeIsAuthorized(
            handler,
            sessionId,
            typeof(SecuredController),
            nameof(SecuredController.Secret));

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public void IsAuthorized_NoSession_Denies()
    {
        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            new StubSessionService());

        bool allowed = InvokeIsAuthorized(
            handler,
            null,
            typeof(SecuredController),
            nameof(SecuredController.Secret));

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public void IsAuthorized_UnknownSession_Denies()
    {
        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            new StubSessionService());

        bool allowed = InvokeIsAuthorized(
            handler,
            "unknown-session-id",
            typeof(SecuredController),
            nameof(SecuredController.Secret));

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public void IsAuthorized_ClassLevelAttribute_Enforced()
    {
        var sessionService = new StubSessionService();

        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            sessionService);

        bool denied = InvokeIsAuthorized(
            handler,
            null,
            typeof(SecuredClassController),
            nameof(SecuredClassController.Secret));

        string sessionId = sessionService.CreateSession(1);

        bool allowed = InvokeIsAuthorized(
            handler,
            sessionId,
            typeof(SecuredClassController),
            nameof(SecuredClassController.Secret));

        Assert.IsFalse(denied);
        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public void IsAuthorized_RemovedSession_Denies()
    {
        var sessionService = new StubSessionService();
        string sessionId = sessionService.CreateSession(1);
        sessionService.RemoveSession(sessionId);

        var handler = new ControllersHandler(
            typeof(ControllersHandlerAuthorizationTests).Assembly,
            "/connection/",
            sessionService);

        bool allowed = InvokeIsAuthorized(
            handler,
            sessionId,
            typeof(SecuredController),
            nameof(SecuredController.Secret));

        Assert.IsFalse(allowed);
    }
}
