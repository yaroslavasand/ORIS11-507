using System.Text;
using System.Text.Json;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.UnitTests.Results;

[TestClass]
public sealed class JsonResultTests
{
    [TestMethod]
    public void BuildBody_Object_SerializesToJson()
    {
        var result = new JsonResult(new
        {
            Id = 15,
            Name = "Alex"
        });

        byte[] body = result.BuildBody();

        using var document = JsonDocument.Parse(body);

        Assert.AreEqual(
            15,
            document.RootElement.GetProperty("Id").GetInt32());

        Assert.AreEqual(
            "Alex",
            document.RootElement.GetProperty("Name").GetString());
    }

    [TestMethod]
    public void BuildBody_CyrillicText_KeepsReadableText()
    {
        var result = new JsonResult(new { Message = "Привет" });

        string json = Encoding.UTF8.GetString(result.BuildBody());

        StringAssert.Contains(json, "Привет");
    }

    [TestMethod]
    public void ContentType_Always_ReturnsJsonMimeType()
    {
        var result = new JsonResult(new { Id = 1 });

        Assert.AreEqual(
            "application/json; charset=utf-8",
            result.ContentType);
    }

    [TestMethod]
    public void StatusCode_DefaultValue_Returns200()
    {
        var result = new JsonResult(new { Id = 1 });

        Assert.AreEqual(200, result.StatusCode);
    }
}
