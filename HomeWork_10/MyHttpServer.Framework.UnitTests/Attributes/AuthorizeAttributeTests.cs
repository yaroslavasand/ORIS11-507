using MyHttpServer.Framework.Attributes;

namespace MyHttpServer.Framework.UnitTests.Attributes;

[TestClass]
public sealed class AuthorizeAttributeTests
{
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

    [TestMethod]
    public void AttributeUsage_AllowsClassAndMethod()
    {
        var usage = typeof(AuthorizeAttribute)
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .Cast<AttributeUsageAttribute>()
            .Single();

        Assert.IsTrue(
            usage.ValidOn.HasFlag(AttributeTargets.Class));
        Assert.IsTrue(
            usage.ValidOn.HasFlag(AttributeTargets.Method));
    }

    [TestMethod]
    public void Method_WithoutAuthorizeAttribute_NotDefined()
    {
        var method = typeof(PlainController)
            .GetMethod(nameof(PlainController.Open))!;

        Assert.IsFalse(
            method.IsDefined(typeof(AuthorizeAttribute), true));
    }

    [TestMethod]
    public void Method_WithAuthorizeAttribute_Defined()
    {
        var method = typeof(SecuredController)
            .GetMethod(nameof(SecuredController.Secret))!;

        Assert.IsTrue(
            method.IsDefined(typeof(AuthorizeAttribute), true));
    }

    [TestMethod]
    public void Class_WithAuthorizeAttribute_Defined()
    {
        Assert.IsTrue(
            typeof(SecuredClassController).IsDefined(
                typeof(AuthorizeAttribute),
                true));
    }
}
