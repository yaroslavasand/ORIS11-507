using System.Reflection;
using MyHttpServer.Framework.Routing;

namespace MyHttpServer.Framework.UnitTests.Routing;

[TestClass]
public sealed class ParameterBinderTests
{
    [TestMethod]
    public void TryCreateArguments_QueryParameters_CreatesArguments()
    {
        MethodInfo method = typeof(BinderSamples)
            .GetMethod(nameof(BinderSamples.Details))!;

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = "15",
            ["name"] = "Alex"
        };

        bool success = ParameterBinder.TryCreateArguments(
            method,
            data,
            out object?[] arguments,
            out string? error);

        Assert.IsTrue(success);
        Assert.IsNull(error);
        Assert.AreEqual(15, arguments[0]);
        Assert.AreEqual("Alex", arguments[1]);
    }

    [TestMethod]
    public void TryCreateArguments_InvalidNumber_ReturnsFalse()
    {
        MethodInfo method = typeof(BinderSamples)
            .GetMethod(nameof(BinderSamples.Details))!;

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = "abc",
            ["name"] = "Alex"
        };

        bool success = ParameterBinder.TryCreateArguments(
            method,
            data,
            out _,
            out string? error);

        Assert.IsFalse(success);
        StringAssert.Contains(error, "id");
    }

    [TestMethod]
    public void TryCreateArguments_MissingRequiredParameter_ReturnsFalse()
    {
        MethodInfo method = typeof(BinderSamples)
            .GetMethod(nameof(BinderSamples.Details))!;

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = "15"
        };

        bool success = ParameterBinder.TryCreateArguments(
            method,
            data,
            out _,
            out string? error);

        Assert.IsFalse(success);
        StringAssert.Contains(error, "name");
    }

    [TestMethod]
    public void TryCreateArguments_MissingOptionalParameter_UsesDefaultValue()
    {
        MethodInfo method = typeof(BinderSamples)
            .GetMethod(nameof(BinderSamples.Search))!;

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["query"] = "test"
        };

        bool success = ParameterBinder.TryCreateArguments(
            method,
            data,
            out object?[] arguments,
            out string? error);

        Assert.IsTrue(success);
        Assert.IsNull(error);
        Assert.AreEqual("test", arguments[0]);
        Assert.AreEqual(1, arguments[1]);
    }

    [TestMethod]
    public void TryCreateArguments_BooleanParameter_ConvertsValue()
    {
        MethodInfo method = typeof(BinderSamples)
            .GetMethod(nameof(BinderSamples.Toggle))!;

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["flag"] = "true"
        };

        bool success = ParameterBinder.TryCreateArguments(
            method,
            data,
            out object?[] arguments,
            out string? error);

        Assert.IsTrue(success);
        Assert.IsNull(error);
        Assert.AreEqual(true, arguments[0]);
    }
}

public static class BinderSamples
{
    public static string Details(int id, string name)
    {
        return $"{id}:{name}";
    }

    public static string Search(string query, int page = 1)
    {
        return $"{query}:{page}";
    }

    public static string Toggle(bool flag)
    {
        return flag.ToString();
    }
}
