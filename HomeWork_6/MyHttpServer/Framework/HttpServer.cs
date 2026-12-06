using System.Net;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.Handlers;

namespace MyHttpServer.Framework;

public class HttpServer
{
    private readonly RequestHandler _requestChain;

    private HttpListener? _listener;

    private CancellationTokenSource? _cts;

    private Task? _listenTask;

    public HttpServer(RequestHandler requestChain)
    {
        _requestChain = requestChain;
    }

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

                await _requestChain.HandleAsync(context);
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
}
