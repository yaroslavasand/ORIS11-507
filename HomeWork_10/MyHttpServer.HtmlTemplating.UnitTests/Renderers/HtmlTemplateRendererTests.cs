using MyHttpServer.HtmlTemplating;

namespace MyHttpServer.HtmlTemplating.UnitTests.Renderers;

[TestClass]
public sealed class HtmlTemplateRendererTests
{
    private HtmlTemplateRenderer _renderer = null!;

    [TestInitialize]
    public void Setup()
    {
        _renderer = new HtmlTemplateRenderer();
    }

    [TestMethod]
    public void RenderFromString_ValidProperty_ReplacesPlaceholder()
    {
        string template = "<h1>${Name}</h1>";
        var model = new { Name = "Alex" };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<h1>Alex</h1>", result);
    }

    [TestMethod]
    public void RenderFromString_MultipleProperties_ReplacesAllPlaceholders()
    {
        string template = "<h1>${Name}</h1><p>${Age}</p>";
        var model = new { Name = "Alex", Age = 20 };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<h1>Alex</h1><p>20</p>", result);
    }

    [TestMethod]
    public void RenderFromString_RepeatedProperty_ReplacesAllOccurrences()
    {
        string template = "<p>${Name}</p><p>${Name}</p>";
        var model = new { Name = "Alex" };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<p>Alex</p><p>Alex</p>", result);
    }

    [TestMethod]
    public void RenderFromString_NestedProperty_ReplacesPlaceholder()
    {
        string template = "<p>${User.Name}</p><p>${User.Email}</p>";
        var model = new
        {
            User = new { Name = "Alex", Email = "alex@example.com" }
        };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual(
            "<p>Alex</p><p>alex@example.com</p>",
            result);
    }

    [TestMethod]
    public void RenderFromString_HtmlInValue_EncodesValue()
    {
        string template = "<p>${Name}</p>";
        var model = new { Name = "<script>alert(1)</script>" };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual(
            "<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>",
            result);
    }

    [TestMethod]
    public void RenderFromString_EmptyTemplate_ReturnsEmptyString()
    {
        var model = new { Name = "Alex" };

        string result = _renderer.RenderFromString("", model);

        Assert.AreEqual("", result);
    }

    [TestMethod]
    public void RenderFromString_TrueCondition_RendersIfBlock()
    {
        string template = "$if(IsActive)<p>активен</p>$endif";
        var model = new { IsActive = true };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<p>активен</p>", result);
    }

    [TestMethod]
    public void RenderFromString_FalseCondition_RendersNothing()
    {
        string template = "$if(IsActive)<p>активен</p>$endif";
        var model = new { IsActive = false };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("", result);
    }

    [TestMethod]
    public void RenderFromString_FalseConditionWithElse_RendersElseBlock()
    {
        string template =
            "$if(IsActive)<p>активен</p>$else<p>неактивен</p>$endif";
        var model = new { IsActive = false };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<p>неактивен</p>", result);
    }

    [TestMethod]
    public void RenderFromString_Collection_RendersAllItems()
    {
        string template =
            "<ul>$foreach(var item in Items)<li>${item}</li>$endfor</ul>";
        var model = new { Items = new[] { "a", "b", "c" } };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual(
            "<ul><li>a</li><li>b</li><li>c</li></ul>",
            result);
    }

    [TestMethod]
    public void RenderFromString_EmptyCollection_ReturnsNoItems()
    {
        string template =
            "<ul>$foreach(var item in Items)<li>${item}</li>$endfor</ul>";
        var model = new { Items = Array.Empty<string>() };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<ul></ul>", result);
    }

    [TestMethod]
    public void RenderFromString_NestedIf_RendersInnerBlock()
    {
        string template =
            "$if(A)$if(B)<p>оба</p>$endif$endif";
        var model = new { A = true, B = true };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<p>оба</p>", result);
    }

    [TestMethod]
    public void RenderFromString_NestedForeach_RendersAllItems()
    {
        string template =
            "$foreach(var row in Rows)" +
            "$foreach(var cell in row.Cells)" +
            "<td>${cell}</td>" +
            "$endfor" +
            "$endfor";
        var model = new
        {
            Rows = new[]
            {
                new { Cells = new[] { "1", "2" } },
                new { Cells = new[] { "3" } }
            }
        };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<td>1</td><td>2</td><td>3</td>", result);
    }

    [TestMethod]
    public void RenderFromString_IfInsideForeach_RendersConditionally()
    {
        string template =
            "$foreach(var user in Users)" +
            "$if(user.IsActive)" +
            "<li>${user.Name} — активен</li>" +
            "$else" +
            "<li>${user.Name} — неактивен</li>" +
            "$endif" +
            "$endfor";
        var model = new
        {
            Users = new[]
            {
                new { Name = "Alex", IsActive = true },
                new { Name = "Maria", IsActive = false }
            }
        };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual(
            "<li>Alex — активен</li><li>Maria — неактивен</li>",
            result);
    }

    [TestMethod]
    public void RenderFromString_ForeachInsideIf_RendersItems()
    {
        string template =
            "$if(Show)" +
            "$foreach(var item in Items)<li>${item}</li>$endfor" +
            "$endif";
        var model = new
        {
            Show = true,
            Items = new[] { "a", "b" }
        };

        string result = _renderer.RenderFromString(template, model);

        Assert.AreEqual("<li>a</li><li>b</li>", result);
    }

    [TestMethod]
    public void RenderFromFile_TemplateFile_RendersContent()
    {
        string filePath = Path.Combine(
            Path.GetTempPath(),
            $"{Guid.NewGuid()}.html");

        try
        {
            File.WriteAllText(filePath, "<h1>${Name}</h1>");
            var model = new { Name = "Alex" };

            string result = _renderer.RenderFromFile(filePath, model);

            Assert.AreEqual("<h1>Alex</h1>", result);
        }
        finally
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    [TestMethod]
    public void RenderToFile_TemplateFile_WritesOutputFile()
    {
        string inputPath = Path.Combine(
            Path.GetTempPath(),
            $"{Guid.NewGuid()}-in.html");

        string outputPath = Path.Combine(
            Path.GetTempPath(),
            $"{Guid.NewGuid()}-out.html");

        try
        {
            File.WriteAllText(inputPath, "<h1>${Name}</h1>");
            var model = new { Name = "Alex" };

            string result = _renderer.RenderToFile(
                inputPath,
                outputPath,
                model);

            Assert.AreEqual("<h1>Alex</h1>", result);
            Assert.IsTrue(File.Exists(outputPath));
            Assert.AreEqual(
                "<h1>Alex</h1>",
                File.ReadAllText(outputPath));
        }
        finally
        {
            if (File.Exists(inputPath))
            {
                File.Delete(inputPath);
            }

            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    [TestMethod]
    public void RenderFromString_MissingEndIf_ThrowsTemplateException()
    {
        string template = "$if(IsActive)<p>активен</p>";
        var model = new { IsActive = true };

        Assert.ThrowsException<TemplateException>(
            () => _renderer.RenderFromString(template, model));
    }

    [TestMethod]
    public void RenderFromString_MissingEndFor_ThrowsTemplateException()
    {
        string template =
            "$foreach(var item in Items)<li>${item}</li>";
        var model = new { Items = new[] { "a" } };

        Assert.ThrowsException<TemplateException>(
            () => _renderer.RenderFromString(template, model));
    }

    [TestMethod]
    public void RenderFromString_UnknownProperty_ThrowsTemplateException()
    {
        string template = "<p>${Unknown}</p>";
        var model = new { Name = "Alex" };

        Assert.ThrowsException<TemplateException>(
            () => _renderer.RenderFromString(template, model));
    }

    [TestMethod]
    public void RenderFromString_InvalidForeachHeader_ThrowsTemplateException()
    {
        string template =
            "$foreach(item in Items)<li>${item}</li>$endfor";
        var model = new { Items = new[] { "a" } };

        Assert.ThrowsException<TemplateException>(
            () => _renderer.RenderFromString(template, model));
    }
}
