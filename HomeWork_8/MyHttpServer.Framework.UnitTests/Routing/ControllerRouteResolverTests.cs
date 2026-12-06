using System.Reflection;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Routing;

namespace MyHttpServer.Framework.UnitTests.Routing;

[TestClass]
public sealed class ControllerRouteResolverTests
{
    private ControllerRouteResolver _resolver = null!;

    [TestInitialize]
    public void Setup()
    {
        _resolver = new ControllerRouteResolver(
            Assembly.GetExecutingAssembly());
    }

    [TestMethod]
    public void FindController_ExistingName_ReturnsControllerType()
    {
        Type? result = _resolver.FindController("sample");

        Assert.AreEqual(typeof(SampleController), result);
    }

    [TestMethod]
    public void FindController_DifferentCase_ReturnsControllerType()
    {
        Type? result = _resolver.FindController("SAMPLE");

        Assert.AreEqual(typeof(SampleController), result);
    }

    [TestMethod]
    public void FindController_UnknownName_ReturnsNull()
    {
        Type? result = _resolver.FindController("missing");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void FindController_ClassWithoutAttribute_IsNotFound()
    {
        Type? result = _resolver.FindController("plain");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void FindMethod_GetRoute_ReturnsGetMethod()
    {
        MethodInfo? result = _resolver.FindMethod(
            typeof(SampleController),
            "index",
            "GET");

        Assert.IsNotNull(result);
        Assert.AreEqual("Index", result.Name);
    }

    [TestMethod]
    public void FindMethod_PostRoute_ReturnsPostMethod()
    {
        MethodInfo? result = _resolver.FindMethod(
            typeof(SampleController),
            "submit",
            "POST");

        Assert.IsNotNull(result);
        Assert.AreEqual("Submit", result.Name);
    }

    [TestMethod]
    public void FindMethod_PostRouteWithGetRequest_ReturnsNull()
    {
        MethodInfo? result = _resolver.FindMethod(
            typeof(SampleController),
            "submit",
            "GET");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void FindMethod_UnknownRoute_ReturnsNull()
    {
        MethodInfo? result = _resolver.FindMethod(
            typeof(SampleController),
            "missing",
            "GET");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void GetControllerName_NameWithSuffix_RemovesSuffix()
    {
        string result = ControllerRouteResolver.GetControllerName(
            typeof(SampleController));

        Assert.AreEqual("Sample", result);
    }

    [TestMethod]
    public void SupportsHttpMethod_GetAttributeAndGetRequest_ReturnsTrue()
    {
        MethodInfo method = typeof(SampleController)
            .GetMethod(nameof(SampleController.Index))!;

        bool result = ControllerRouteResolver.SupportsHttpMethod(
            method,
            "GET");

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void SupportsHttpMethod_GetAttributeAndPostRequest_ReturnsFalse()
    {
        MethodInfo method = typeof(SampleController)
            .GetMethod(nameof(SampleController.Index))!;

        bool result = ControllerRouteResolver.SupportsHttpMethod(
            method,
            "POST");

        Assert.IsFalse(result);
    }
}

[Controller]
public sealed class SampleController : BaseController
{
    [Get]
    public IHttpResult Index()
    {
        return Html("ok");
    }

    [Post]
    public IHttpResult Submit()
    {
        return Html("ok");
    }
}

public sealed class PlainController : BaseController
{
    [Get]
    public IHttpResult Index()
    {
        return Html("ok");
    }
}
