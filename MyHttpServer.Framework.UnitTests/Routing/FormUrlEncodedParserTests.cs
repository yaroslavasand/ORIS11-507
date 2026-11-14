using MyHttpServer.Framework.Routing;

namespace MyHttpServer.Framework.UnitTests.Routing;

[TestClass]
public sealed class FormUrlEncodedParserTests
{
    [TestMethod]
    public void Parse_SimplePairs_ReturnsAllValues()
    {
        var result = FormUrlEncodedParser.Parse(
            "name=Student&message=Hello");

        Assert.AreEqual("Student", result["name"]);
        Assert.AreEqual("Hello", result["message"]);
    }

    [TestMethod]
    public void Parse_PlusSign_DecodesAsSpace()
    {
        var result = FormUrlEncodedParser.Parse(
            "message=hello+world");

        Assert.AreEqual("hello world", result["message"]);
    }

    [TestMethod]
    public void Parse_PercentEncodedCyrillic_DecodesUtf8()
    {
        var result = FormUrlEncodedParser.Parse(
            "name=%D0%90%D0%BB%D0%B5%D0%BA%D1%81");

        Assert.AreEqual("Алекс", result["name"]);
    }

    [TestMethod]
    public void Parse_PercentEncodedCharacters_DecodesValue()
    {
        var result = FormUrlEncodedParser.Parse(
            "email=user%40example.com");

        Assert.AreEqual("user@example.com", result["email"]);
    }

    [TestMethod]
    public void Parse_EmptyString_ReturnsEmptyDictionary()
    {
        var result = FormUrlEncodedParser.Parse("");

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Parse_KeyWithoutValue_ReturnsEmptyValue()
    {
        var result = FormUrlEncodedParser.Parse("flag");

        Assert.AreEqual("", result["flag"]);
    }
}
