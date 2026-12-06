using System.Net;
using System.Text.Json;

namespace MyHttpServer;

public class HttpServer
{
    private HttpListener? _listener;

    private CancellationTokenSource? _cts;

    private Task? _listenTask;

    private string _indexFilePath = string.Empty;

    public bool IsRunning { get; private set; }

    public void Start()
    {
        if (!TryLoadSettings(out ServerSettings settings))
        {
            return;
        }

        _indexFilePath = Path.Combine(
            AppContext.BaseDirectory,
            settings.PublicDirectoryPath,
            "index.html");

        if (!File.Exists(_indexFilePath))
        {
            Console.WriteLine(
                $"Файл index.html не найден в папке \"{settings.PublicDirectoryPath}\". Сервер не запущен.");

            return;
        }

        string address =
            $"http://{settings.Domain}:{settings.Port}/{settings.Path.Trim('/')}/";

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
        try
        {
            Console.WriteLine(
                $"Получен запрос: {context.Request.HttpMethod} {context.Request.Url?.LocalPath}");

            byte[] buffer = await File.ReadAllBytesAsync(_indexFilePath);

            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = buffer.Length;

            await context.Response.OutputStream.WriteAsync(buffer);
            context.Response.Close();

            Console.WriteLine(
                $"Отправлен ответ: 200 OK ({buffer.Length} байт)");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка при отправке ответа: {ex.Message}");

            context.Response.Abort();
        }
    }

    private static bool TryLoadSettings(out ServerSettings settings)
    {
        settings = new ServerSettings();

        string settingsPath = Path.Combine(
            AppContext.BaseDirectory, "settings.json");

        try
        {
            if (!File.Exists(settingsPath))
            {
                Console.WriteLine(
                    "Файл settings.json не найден. Сервер не запущен.");

                return false;
            }

            string json = File.ReadAllText(settingsPath);

            settings = JsonSerializer.Deserialize<ServerSettings>(json)
                       ?? throw new InvalidOperationException(
                           "файл настроек пуст или имеет неверный формат");

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка чтения settings.json: {ex.Message}. Сервер не запущен.");

            return false;
        }
    }
}
