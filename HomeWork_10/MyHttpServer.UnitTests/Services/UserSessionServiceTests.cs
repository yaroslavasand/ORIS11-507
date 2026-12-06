using MyHttpServer.Services.Authentication;

namespace MyHttpServer.UnitTests.Services;

[TestClass]
public sealed class UserSessionServiceTests
{
    [TestMethod]
    public void CreateSession_ReturnsNonEmptyId()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(1);

        Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
    }

    [TestMethod]
    public void GetUserId_ActiveSession_ReturnsUserId()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(42);

        int? userId = service.GetUserId(sessionId);

        Assert.AreEqual(42, userId);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void GetUserId_MissingSessionId_ReturnsNull(
        string? sessionId)
    {
        var service = new UserSessionService();

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_UnknownSession_ReturnsNull()
    {
        var service = new UserSessionService();

        Assert.IsNull(
            service.GetUserId("unknown-session-id"));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_ReturnsNull()
    {
        var service = new UserSessionService(
            TimeSpan.FromMilliseconds(-1));

        string sessionId = service.CreateSession(1);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_ActiveSession_SessionInvalidated()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(1);

        service.RemoveSession(sessionId);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_NullSessionId_DoesNotThrow()
    {
        var service = new UserSessionService();

        service.RemoveSession(null);
    }

    [TestMethod]
    public void CreateSession_MultipleSessions_UniqueIds()
    {
        var service = new UserSessionService();

        var ids = Enumerable
            .Range(0, 100)
            .Select(index => service.CreateSession(index))
            .ToArray();

        Assert.AreEqual(
            ids.Length,
            ids.Distinct().Count());
    }

    [TestMethod]
    public void GetUserId_OtherSession_ReturnsOtherUser()
    {
        var service = new UserSessionService();
        string first = service.CreateSession(1);
        string second = service.CreateSession(2);

        Assert.AreEqual(1, service.GetUserId(first));
        Assert.AreEqual(2, service.GetUserId(second));
    }
}
