using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Configuration;

namespace MyHttpServer.Framework.Handlers;

public class ControllersHandler : RequestHandler
{
    private readonly Assembly _controllersAssembly;

    public ControllersHandler(Assembly controllersAssembly)
    {
        _controllersAssembly = controllersAssembly;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        ServerSettings settings = ConfigurationManager.Instance.Settings;

        string urlPathPrefix = "/" + settings.Path.Trim('/');

        string rawPath = context.Request.Url?.LocalPath ?? "/";

        string relativePath = rawPath;

        if (relativePath.StartsWith(urlPathPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            relativePath = relativePath[urlPathPrefix.Length..];
        }

        string[] segments = relativePath.Split(
            '/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length < 2)
        {
            await HandleNextAsync(context);
            return;
        }

        bool isGet = context.Request.HttpMethod.Equals(
            "GET", StringComparison.OrdinalIgnoreCase);

        bool isPost = context.Request.HttpMethod.Equals(
            "POST", StringComparison.OrdinalIgnoreCase);

        if (!isGet && !isPost)
        {
            await HandleNextAsync(context);
            return;
        }

        Type? controllerType = FindController(segments[0]);

        if (controllerType is null)
        {
            await HandleNextAsync(context);
            return;
        }

        MethodInfo? method = FindMethod(
            controllerType, segments[1], isGet);

        if (method is null)
        {
            await HandleNextAsync(context);
            return;
        }

        Dictionary<string, string> values =
            await GetParameterValuesAsync(context, isPost);

        if (!TryBindArguments(method, values,
                out object?[] arguments, out string? error))
        {
            await SendBadRequestAsync(context, error!);
            return;
        }

        object controller = Activator.CreateInstance(controllerType)!;

        if (controller is BaseController baseController)
        {
            baseController.SetContext(context);
        }

        try
        {
            object? result = method.Invoke(controller, arguments);

            if (result is Task<IHttpResult> resultTask)
            {
                result = await resultTask;
            }
            else if (result is Task task)
            {
                await task;
                result = null;
            }

            if (result is not IHttpResult httpResult)
            {
                await SendErrorAsync(context,
                    $"Метод {controllerType.Name}.{method.Name} " +
                    "не вернул IHttpResult.");

                return;
            }

            await httpResult.ExecuteAsync(context.Response);
            context.Response.Close();

            Console.WriteLine(
                $"Вызван метод {controllerType.Name}.{method.Name}()");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка при вызове {controllerType.Name}.{method.Name}: " +
                $"{ex.InnerException?.Message ?? ex.Message}");

            await SendErrorAsync(context,
                "Внутренняя ошибка сервера.");
        }
    }

    private Type? FindController(string controllerName)
    {
        return _controllersAssembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false }
                           && type.GetCustomAttribute<ControllerAttribute>()
                               is not null)
            .FirstOrDefault(type => type.Name.Equals(
                controllerName + "Controller",
                StringComparison.OrdinalIgnoreCase));
    }

    private static MethodInfo? FindMethod(
        Type controllerType, string methodName, bool isGet)
    {
        return controllerType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance
                        | BindingFlags.DeclaredOnly)
            .FirstOrDefault(method =>
                method.Name.Equals(methodName,
                    StringComparison.OrdinalIgnoreCase)
                && (isGet
                    ? method.GetCustomAttribute<GetAttribute>() is not null
                    : method.GetCustomAttribute<PostAttribute>()
                        is not null));
    }

    private static async Task<Dictionary<string, string>>
        GetParameterValuesAsync(HttpListenerContext context, bool isPost)
    {
        var values = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (string? key in context.Request.QueryString.AllKeys)
        {
            if (key is not null)
            {
                values[key] = context.Request.QueryString[key] ?? "";
            }
        }

        bool isForm = context.Request.ContentType?.StartsWith(
                          "application/x-www-form-urlencoded",
                          StringComparison.OrdinalIgnoreCase) == true;

        if (isPost && context.Request.HasEntityBody && isForm)
        {
            using var reader = new StreamReader(
                context.Request.InputStream,
                context.Request.ContentEncoding);

            string body = await reader.ReadToEndAsync();

            foreach (string pair in body.Split(
                         '&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] keyValue = pair.Split('=', 2);

                string key = Uri.UnescapeDataString(
                    keyValue[0].Replace('+', ' '));

                string value = keyValue.Length > 1
                    ? Uri.UnescapeDataString(
                        keyValue[1].Replace('+', ' '))
                    : "";

                values[key] = value;
            }
        }

        return values;
    }

    private static bool TryBindArguments(
        MethodInfo method,
        Dictionary<string, string> values,
        out object?[] arguments,
        out string? error)
    {
        ParameterInfo[] parameters = method.GetParameters();

        arguments = new object?[parameters.Length];
        error = null;

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];

            if (!values.TryGetValue(parameter.Name!, out string? raw)
                || string.IsNullOrWhiteSpace(raw))
            {
                if (parameter.HasDefaultValue)
                {
                    arguments[i] = parameter.DefaultValue;
                    continue;
                }

                error =
                    $"Отсутствует обязательный параметр \"{parameter.Name}\".";

                return false;
            }

            try
            {
                arguments[i] = ConvertValue(raw, parameter.ParameterType);
            }
            catch (Exception)
            {
                error =
                    $"Некорректное значение параметра \"{parameter.Name}\".";

                return false;
            }
        }

        return true;
    }

    private static object? ConvertValue(string raw, Type targetType)
    {
        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (type == typeof(string))
        {
            return raw;
        }

        if (type.IsEnum)
        {
            return Enum.Parse(type, raw, true);
        }

        return Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
    }

    private static async Task SendBadRequestAsync(
        HttpListenerContext context, string message)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(
            $"<!DOCTYPE html><html><body><h1>400 Bad Request</h1><p>{message}</p></body></html>");

        context.Response.StatusCode = 400;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        context.Response.Headers["Server"] = "MyHttpServer/1.0";

        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();

        Console.WriteLine($"Некорректный запрос: {message} (400)");
    }

    private static async Task SendErrorAsync(
        HttpListenerContext context, string message)
    {
        if (context.Response.OutputStream.CanWrite is false)
        {
            return;
        }

        byte[] buffer = Encoding.UTF8.GetBytes(
            $"<!DOCTYPE html><html><body><h1>500 Internal Server Error</h1><p>{message}</p></body></html>");

        try
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = buffer.Length;
            context.Response.Headers["Server"] = "MyHttpServer/1.0";

            await context.Response.OutputStream.WriteAsync(buffer);
            context.Response.Close();
        }
        catch (Exception)
        {
            context.Response.Abort();
        }

        Console.WriteLine($"Ошибка обработки: {message} (500)");
    }
}
