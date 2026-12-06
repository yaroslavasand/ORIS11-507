using MyHttpServer.Controllers;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.UnitTests.Controllers;

[TestClass]
public sealed class HomeworkControllerTests
{
    [TestMethod]
    public async Task Send_EmptyEmail_Returns400()
    {
        var controller = new HomeworkController();

        IHttpResult result = await controller.Send("");

        var textResult = (TextResult)result;
        Assert.AreEqual(400, textResult.StatusCode);
    }

    [TestMethod]
    [DataRow(" ")]
    [DataRow("   ")]
    [DataRow("\t")]
    [DataRow("\n")]
    public async Task Send_WhitespaceEmail_Returns400(string email)
    {
        var controller = new HomeworkController();

        IHttpResult result = await controller.Send(email);

        var textResult = (TextResult)result;
        Assert.AreEqual(400, textResult.StatusCode);
    }

    [TestMethod]
    [DataRow("не-почта")]
    [DataRow("user@")]
    [DataRow("@example.com")]
    [DataRow("user@@example.com")]
    public async Task Send_InvalidEmail_Returns400(string email)
    {
        var controller = new HomeworkController();

        IHttpResult result = await controller.Send(email);

        var textResult = (TextResult)result;
        Assert.AreEqual(400, textResult.StatusCode);
    }
}
