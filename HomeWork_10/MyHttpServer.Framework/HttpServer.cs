using System.Net;
using System.Reflection;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework;

public sealed class HttpServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly RequestHandler _chain;

    public string Address { get; }

    public HttpServer(IUserSessionService sessionService)
    {
        ServerSettings settings = ConfigurationManager.Instance.Settings;

        string basePath = "/" + settings.Path.Trim('/') + "/";

        Address = $"http://{settings.Host}:{settings.Port}{basePath}";

        string staticDirectory = Path.Combine(
            AppContext.BaseDirectory,
            settings.PublicDirectoryPath);

        var staticFilesHandler = new StaticFilesHandler(
            staticDirectory,
            basePath,
            "login-page/login.html");

        var controllersHandler = new ControllersHandler(
            Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly(),
            basePath,
            sessionService);

        var notFoundHandler = new NotFoundHandler();

        staticFilesHandler
            .SetNext(controllersHandler)
            .SetNext(notFoundHandler);

        _chain = staticFilesHandler;

        _listener.Prefixes.Add(Address);
    }

    public async Task StartAsync()
    {
        _listener.Start();

        Console.WriteLine($"Сервер запущен: {Address}");
        Console.WriteLine("Для остановки введите stop.");

        try
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;

                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (HttpListenerException)
                    when (!_listener.IsListening)
                {
                    break;
                }
                catch (ObjectDisposedException)
                    when (!_listener.IsListening)
                {
                    break;
                }

                Console.WriteLine(
                    $"{context.Request.HttpMethod} " +
                    context.Request.RawUrl);

                await SendResponseAsync(context);
            }
        }
        finally
        {
            Console.WriteLine("Сервер остановлен.");
        }
    }

    private async Task SendResponseAsync(HttpListenerContext context)
    {
        try
        {
            context.Response.Headers["Server"] = "MyHttpServer/1.0";

            await _chain.HandleAsync(context);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка запроса: {ex.GetBaseException().Message}");

            try
            {
                await new TextResult("Внутренняя ошибка сервера.", 500)
                    .ExecuteAsync(context.Response);
            }
            catch
            {
            }
        }
        finally
        {
            try
            {
                context.Response.Close();
            }
            catch
            {
            }
        }
    }

    public void Stop()
    {
        if (_listener.IsListening)
        {
            _listener.Stop();
        }
    }

    public void Dispose()
    {
        Stop();
        _listener.Close();
    }
}
