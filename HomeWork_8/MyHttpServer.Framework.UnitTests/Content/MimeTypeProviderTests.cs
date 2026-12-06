using MyHttpServer.Framework.Content;

namespace MyHttpServer.Framework.UnitTests.Content;

[TestClass]
public sealed class MimeTypeProviderTests
{
    [TestMethod]
    [DataRow("index.html", "text/html; charset=utf-8")]
    [DataRow("page.htm", "text/html; charset=utf-8")]
    [DataRow("style.css", "text/css; charset=utf-8")]
    [DataRow("app.js", "text/javascript; charset=utf-8")]
    [DataRow("data.json", "application/json; charset=utf-8")]
    [DataRow("logo.png", "image/png")]
    [DataRow("photo.jpg", "image/jpeg")]
    [DataRow("photo.jpeg", "image/jpeg")]
    [DataRow("icon.svg", "image/svg+xml")]
    [DataRow("anim.gif", "image/gif")]
    [DataRow("favicon.ico", "image/x-icon")]
    [DataRow("font.woff", "font/woff")]
    [DataRow("font.woff2", "font/woff2")]
    [DataRow("doc.pdf", "application/pdf")]
    public void GetMimeType_KnownExtension_ReturnsMimeType(
        string fileName,
        string expected)
    {
        string result = MimeTypeProvider.GetMimeType(fileName);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("archive.xyz")]
    [DataRow("noextension")]
    public void GetMimeType_UnknownExtension_ReturnsOctetStream(
        string fileName)
    {
        string result = MimeTypeProvider.GetMimeType(fileName);

        Assert.AreEqual("application/octet-stream", result);
    }

    [TestMethod]
    public void GetMimeType_UppercaseExtension_ReturnsMimeType()
    {
        string result = MimeTypeProvider.GetMimeType("INDEX.HTML");

        Assert.AreEqual("text/html; charset=utf-8", result);
    }
}
