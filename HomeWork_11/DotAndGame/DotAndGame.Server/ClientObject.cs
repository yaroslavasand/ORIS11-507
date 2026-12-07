using System.Net.Sockets;

namespace DotAndGame.Server;

public class ClientObject
{
    protected internal string Id { get; } = Guid.NewGuid().ToString();
    protected internal StreamWriter Writer { get; }
    protected internal StreamReader Reader { get; }

    private readonly TcpClient _client;
    private readonly ServerObject _server;

    private string? _userName;

    public ClientObject(TcpClient tcpClient, ServerObject server)
    {
        _client = tcpClient;
        _server = server;

        NetworkStream stream = tcpClient.GetStream();
        Reader = new StreamReader(stream);
        Writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task ProcessAsync()
    {
        try
        {
            _userName = await Reader.ReadLineAsync();

            string message = $"{_userName} вошел в чат";
            await _server.BroadcastMessageAsync(message, Id);
            Console.WriteLine(message);

            while (true)
            {
                try
                {
                    message = await Reader.ReadLineAsync();

                    if (string.IsNullOrEmpty(message))
                    {
                        if (Reader.EndOfStream)
                        {
                            throw new IOException("Соединение закрыто.");
                        }

                        continue;
                    }

                    message = $"{_userName}: {message}";
                    Console.WriteLine(message);
                    await _server.BroadcastMessageAsync(message, Id);
                }
                catch
                {
                    message = $"{_userName} покинул чат";
                    Console.WriteLine(message);
                    await _server.BroadcastMessageAsync(message, Id);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            _server.RemoveConnection(Id);
            Close();
        }
    }

    protected internal void Close()
    {
        Writer.Close();
        Reader.Close();
        _client.Close();
    }
}
