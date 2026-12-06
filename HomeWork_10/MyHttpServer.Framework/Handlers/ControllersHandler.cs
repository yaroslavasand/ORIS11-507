using System.Collections.Specialized;
using System.Net;
using System.Reflection;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Routing;

namespace MyHttpServer.Framework.Handlers;

public sealed class ControllersHandler : RequestHandler
{
    private const int MaxBodyBytes = 16_384;

    private readonly string _basePath;
    private readonly ControllerRouteResolver _routeResolver;
    private readonly IUserSessionService _sessionService;

    public ControllersHandler(
        Assembly assembly,
        string basePath,
        IUserSessionService sessionService)
    {
        _basePath = basePath;
        _routeResolver = new ControllerRouteResolver(assembly);
        _sessionService = sessionService;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        HttpListenerRequest request = context.Request;
        string path = request.Url?.AbsolutePath ?? "";

        if (!path.StartsWith(_basePath, StringComparison.Ordinal))
        {
            await HandleNextAsync(context);
            return;
        }

        string[] segments = path[_basePath.Length..]
            .Trim('/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length != 2)
        {
            await HandleNextAsync(context);
            return;
        }

        Type? controllerType = _routeResolver.FindController(segments[0]);

        if (controllerType is null)
        {
            await HandleNextAsync(context);
            return;
        }

        MethodInfo? method = _routeResolver.FindMethod(
            controllerType,
            segments[1],
            request.HttpMethod);

        if (method is null)
        {
            await HandleNextAsync(context);
            return;
        }

        if (!IsAuthorized(context, controllerType, method))
        {
            context.Response.StatusCode = 401;
            context.Response.Close();

            return;
        }

        var data = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        NameValueCollection query = request.QueryString;

        foreach (string? key in query.AllKeys)
        {
            if (key is not null)
            {
                data[key] = query[key] ?? "";
            }
        }

        if (request.HasEntityBody)
        {
            string contentType = request.ContentType?
                .Split(';')[0]
                .Trim() ?? "";

            if (!contentType.Equals(
                    "application/x-www-form-urlencoded",
                    StringComparison.OrdinalIgnoreCase))
            {
                await new TextResult(
                    "Поддерживается только обычная HTML-форма.",
                    415)
                    .ExecuteAsync(context.Response);
                return;
            }

            if (request.ContentLength64 > MaxBodyBytes)
            {
                await new TextResult("Слишком большой запрос.", 413)
                    .ExecuteAsync(context.Response);
                return;
            }

            using var body = new MemoryStream();
            byte[] buffer = new byte[4096];

            while (true)
            {
                int read = await request.InputStream.ReadAsync(buffer);

                if (read == 0)
                {
                    break;
                }

                if (body.Length + read > MaxBodyBytes)
                {
                    await new TextResult("Слишком большой запрос.", 413)
                        .ExecuteAsync(context.Response);
                    return;
                }

                body.Write(buffer, 0, read);
            }

            string formText = request.ContentEncoding.GetString(
                body.ToArray());

            var form = FormUrlEncodedParser.Parse(formText);

            foreach (KeyValuePair<string, string> pair in form)
            {
                data[pair.Key] = pair.Value;
            }
        }

        if (!ParameterBinder.TryCreateArguments(
                method,
                data,
                out object?[] arguments,
                out string? error))
        {
            await new TextResult(error!, 400)
                .ExecuteAsync(context.Response);
            return;
        }

        object controller = Activator.CreateInstance(controllerType)
            ?? throw new InvalidOperationException(
                "Не удалось создать контроллер.");

        if (controller is BaseController baseController)
        {
            baseController.Initialize(context, _sessionService);
        }

        object? result = method.Invoke(controller, arguments);

        if (result is Task task)
        {
            await task;

            result = task.GetType()
                .GetProperty("Result")?
                .GetValue(task);
        }

        if (result is not IHttpResult httpResult)
        {
            throw new InvalidOperationException(
                $"Метод {controllerType.Name}.{method.Name} " +
                "должен возвращать IHttpResult.");
        }

        await httpResult.ExecuteAsync(context.Response);
    }

    private bool IsAuthorized(
        HttpListenerContext context,
        Type controllerType,
        MethodInfo method)
    {
        return IsAuthorized(
            context.Request.Cookies["sessionId"]?.Value,
            controllerType,
            method);
    }

    private bool IsAuthorized(
        string? sessionId,
        Type controllerType,
        MethodInfo method)
    {
        bool requiresAuthorization =
            controllerType.IsDefined(
                typeof(AuthorizeAttribute), true)
            || method.IsDefined(
                typeof(AuthorizeAttribute), true);

        if (!requiresAuthorization)
        {
            return true;
        }

        int? userId = _sessionService.GetUserId(sessionId);

        return userId.HasValue;
    }
}
