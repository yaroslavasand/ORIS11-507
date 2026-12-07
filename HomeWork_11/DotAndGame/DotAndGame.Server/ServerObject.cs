using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

public class ServerObject
{
    private readonly TcpListener _listener = new(IPAddress.Any, 8888);
    private readonly List<ClientObject> _clients = new();

    protected internal void AddConnection(ClientObject client)
    {
        _clients.Add(client);
    }

    protected internal void RemoveConnection(string id)
    {
        ClientObject? client = _clients.FirstOrDefault(c => c.Id == id);

        if (client is not null)
        {
            _clients.Remove(client);
        }
    }

    protected internal async Task ListenAsync()
    {
        try
        {
            _listener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient = await _listener.AcceptTcpClientAsync();

                var client = new ClientObject(tcpClient, this);
                AddConnection(client);

                _ = client.ProcessAsync();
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

    protected internal async Task BroadcastMessageAsync(string message, string id)
    {
        foreach (ClientObject client in _clients)
        {
            if (client.Id != id)
            {
                await client.Writer.WriteLineAsync(message);
            }
        }
    }

    protected internal void Disconnect()
    {
        foreach (ClientObject client in _clients)
        {
            client.Close();
        }

        _listener.Stop();
    }
}
