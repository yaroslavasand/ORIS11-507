using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

public class TcpGameServer
{
    private readonly TcpListener _listener = new(IPAddress.Any, 8888);
    private readonly List<ClientHandler> _clients = new();
    private readonly GameState _gameState = new();

    public GameState GameState => _gameState;

    public async Task ListenAsync()
    {
        try
        {
            _listener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient = await _listener.AcceptTcpClientAsync();

                var handler = new ClientHandler(tcpClient, this);
                AddClient(handler);

                _ = handler.ProcessAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            Disconnect();
        }
    }

    public void AddClient(ClientHandler handler)
    {
        lock (_gameState.Sync)
        {
            _clients.Add(handler);
        }
    }

    public void RemoveClient(ClientHandler handler)
    {
        lock (_gameState.Sync)
        {
            _clients.Remove(handler);
        }
    }

    public async Task BroadcastAsync(string json)
    {
        List<ClientHandler> clients;

        lock (_gameState.Sync)
        {
            clients = _clients.ToList();
        }

        foreach (ClientHandler client in clients)
        {
            try
            {
                await client.SendAsync(json);
            }
            catch (Exception)
            {
            }
        }
    }

    private void Disconnect()
    {
        List<ClientHandler> clients;

        lock (_gameState.Sync)
        {
            clients = _clients.ToList();
        }

        foreach (ClientHandler client in clients)
        {
            client.Close();
        }

        _listener.Stop();
    }
}
