using System.Text;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.UnitTests.Results;

[TestClass]
public sealed class HtmlResultTests
{
    [TestMethod]
    public void BuildBody_HtmlString_ReturnsUtf8Bytes()
    {
        var result = new HtmlResult("<h1>Привет</h1>");

        byte[] body = result.BuildBody();

        Assert.AreEqual(
            "<h1>Привет</h1>",
            Encoding.UTF8.GetString(body));
    }

    [TestMethod]
    public void ContentType_Always_ReturnsHtmlMimeType()
    {
        var result = new HtmlResult("<p>text</p>");

        Assert.AreEqual(
            "text/html; charset=utf-8",
            result.ContentType);
    }

    [TestMethod]
    public void StatusCode_DefaultValue_Returns200()
    {
        var result = new HtmlResult("<p>text</p>");

        Assert.AreEqual(200, result.StatusCode);
    }

    [TestMethod]
    public void StatusCode_CustomValue_ReturnsCustomStatus()
    {
        var result = new HtmlResult("<p>text</p>", 201);

        Assert.AreEqual(201, result.StatusCode);
    }
}
