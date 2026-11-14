using MyHttpServer.Framework.Results;
using MyHttpServer.HtmlTemplating;

namespace MyHttpServer.Framework.UnitTests.Results;

[TestClass]
public sealed class PageResultTests
{
    [TestMethod]
    public void Render_ValidTemplate_ReturnsRenderedHtml()
    {
        var renderer = new FakeTemplateRenderer("<h1>Готово</h1>");
        var model = new { Name = "Alex" };
        var result = new PageResult("User/Profile.html", model, renderer);

        string html = result.Render();

        Assert.AreEqual("<h1>Готово</h1>", html);
    }

    [TestMethod]
    public void Render_ValidTemplate_PassesPathAndModelToRenderer()
    {
        var renderer = new FakeTemplateRenderer("<h1>Готово</h1>");
        var model = new { Name = "Alex" };
        var result = new PageResult("User/Profile.html", model, renderer);

        result.Render();

        Assert.AreEqual("User/Profile.html", renderer.LastFilePath);
        Assert.AreSame(model, renderer.LastModel);
    }

    [TestMethod]
    public void StatusCode_DefaultValue_Returns200()
    {
        var renderer = new FakeTemplateRenderer("<h1>Готово</h1>");
        var result = new PageResult("page.html", new { }, renderer);

        Assert.AreEqual(200, result.StatusCode);
    }
}

public sealed class FakeTemplateRenderer : IHtmlTemplateRenderer
{
    private readonly string _html;

    public string? LastFilePath { get; private set; }

    public object? LastModel { get; private set; }

    public FakeTemplateRenderer(string html)
    {
        _html = html;
    }

    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        return _html;
    }

    public string RenderFromFile(string filePath, object dataModel)
    {
        LastFilePath = filePath;
        LastModel = dataModel;
        return _html;
    }

    public string RenderToFile(
        string inputFilePath,
        string outputFilePath,
        object dataModel)
    {
        return _html;
    }
}
