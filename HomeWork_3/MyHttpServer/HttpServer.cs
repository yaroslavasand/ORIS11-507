using System.Net;

namespace MyHttpServer;

public class HttpServer
{
    private HttpListener? _listener;

    private CancellationTokenSource? _cts;

    private Task? _listenTask;

    private string _staticRootPath = string.Empty;

    private string _urlPathPrefix = string.Empty;

    public bool IsRunning { get; private set; }

    public void Start()
    {
        ServerSettings settings;

        try
        {
            settings = ConfigurationManager.Instance.Settings;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка загрузки настроек: {ex.Message}. Сервер не запущен.");

            return;
        }

        _staticRootPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, settings.PublicDirectoryPath));

        if (!Directory.Exists(_staticRootPath))
        {
            Console.WriteLine(
                $"Каталог \"{settings.PublicDirectoryPath}\" не найден. Сервер не запущен.");

            return;
        }

        _urlPathPrefix = "/" + settings.Path.Trim('/');

        string address =
            $"http://{settings.Domain}:{settings.Port}{_urlPathPrefix}/";

        try
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add(address);
            _listener.Start();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка запуска сервера: {ex.Message}");
            return;
        }

        _cts = new CancellationTokenSource();
        IsRunning = true;

        Console.WriteLine($"Сервер запущен: {address}");
        Console.WriteLine("Для остановки сервера введите команду /stop");

        _listenTask = Task.Run(() => ListenAsync(_cts.Token));
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        Console.WriteLine("Остановка сервера...");

        IsRunning = false;
        _cts?.Cancel();

        try
        {
            _listener?.Stop();
            _listenTask?.Wait();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при остановке сервера: {ex.Message}");
        }

        _listener?.Close();

        Console.WriteLine("Сервер остановлен.");
    }

    private async Task ListenAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested
               && _listener is { IsListening: true })
        {
            try
            {
                HttpListenerContext context =
                    await _listener.GetContextAsync();

                await ProcessRequestAsync(context);
            }
            catch (HttpListenerException)
                when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (ObjectDisposedException)
                when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Ошибка при обработке запроса: {ex.Message}");
            }
        }
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        string rawPath = context.Request.Url?.LocalPath ?? "/";

        Console.WriteLine(
            $"Получен запрос: {context.Request.HttpMethod} {rawPath}");

        try
        {
            string relativePath = rawPath;

            if (relativePath.StartsWith(_urlPathPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                relativePath = relativePath[_urlPathPrefix.Length..];
            }

            if (relativePath.EndsWith('/'))
            {
                relativePath += "index.html";
            }

            relativePath = Uri.UnescapeDataString(
                relativePath.TrimStart('/'));

            string filePath = Path.GetFullPath(
                Path.Combine(_staticRootPath,
                    relativePath.Replace('/', Path.DirectorySeparatorChar)));

            if (!filePath.StartsWith(_staticRootPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                await SendNotFoundAsync(context, rawPath);
                return;
            }

            if (!File.Exists(filePath))
            {
                await SendNotFoundAsync(context, rawPath);
                return;
            }

            string mimeType = MimeTypes.GetMimeType(filePath);

            context.Response.StatusCode = 200;
            context.Response.ContentType = mimeType.StartsWith("text/")
                ? $"{mimeType}; charset=utf-8"
                : mimeType;
            context.Response.ContentLength64 = new FileInfo(filePath).Length;
            context.Response.Headers["Server"] = "MyHttpServer/1.0";

            await using (FileStream fileStream =
                         new(filePath, FileMode.Open, FileAccess.Read,
                             FileShare.Read))
            {
                await fileStream.CopyToAsync(
                    context.Response.OutputStream);
            }

            context.Response.Close();

            Console.WriteLine(
                $"Отправлен файл: {relativePath} ({mimeType})");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка при отправке ответа: {ex.Message}");

            context.Response.Abort();
        }
    }

    private static async Task SendNotFoundAsync(
        HttpListenerContext context, string rawPath)
    {
        const string notFoundPage =
            "<!DOCTYPE html><html><body><h1>404 Not Found</h1></body></html>";

        byte[] buffer = System.Text.Encoding.UTF8.GetBytes(notFoundPage);

        context.Response.StatusCode = 404;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        context.Response.Headers["Server"] = "MyHttpServer/1.0";

        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();

        Console.WriteLine($"Ресурс не найден: {rawPath} (404)");
    }
}
