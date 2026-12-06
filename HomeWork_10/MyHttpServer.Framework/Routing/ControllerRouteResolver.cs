using System.Reflection;
using MyHttpServer.Framework.Attributes;

namespace MyHttpServer.Framework.Routing;

public sealed class ControllerRouteResolver
{
    private readonly Type[] _controllers;

    public ControllerRouteResolver(Assembly assembly)
    {
        _controllers = assembly.GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract &&
                type.GetCustomAttribute<ControllerAttribute>() is not null)
            .ToArray();
    }

    public Type? FindController(string name)
    {
        return _controllers.FirstOrDefault(type =>
            string.Equals(
                GetControllerName(type),
                name,
                StringComparison.OrdinalIgnoreCase));
    }

    public MethodInfo? FindMethod(
        Type controllerType,
        string route,
        string httpMethod)
    {
        return controllerType
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly)
            .FirstOrDefault(candidate =>
                string.Equals(
                    candidate.Name,
                    route,
                    StringComparison.OrdinalIgnoreCase) &&
                SupportsHttpMethod(candidate, httpMethod));
    }

    public static string GetControllerName(Type controllerType)
    {
        const string suffix = "Controller";

        string name = controllerType.Name;

        return name.EndsWith(suffix, StringComparison.Ordinal)
            ? name[..^suffix.Length]
            : name;
    }

    public static bool SupportsHttpMethod(
        MethodInfo method,
        string httpMethod)
    {
        return httpMethod switch
        {
            "GET" => method.GetCustomAttribute<GetAttribute>() is not null,
            "POST" => method.GetCustomAttribute<PostAttribute>() is not null,
            _ => false
        };
    }
}
