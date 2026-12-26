using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class ClientHandler
{
    private readonly TcpClient _client;
    private readonly TcpGameServer _server;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private Player? _player;

    public ClientHandler(TcpClient tcpClient, TcpGameServer server)
    {
        _client = tcpClient;
        _server = server;

        NetworkStream stream = tcpClient.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task SendAsync(string json)
    {
        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(json);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task ProcessAsync()
    {
        GameState gameState = _server.GameState;

        try
        {
            string? joinLine = await _reader.ReadLineAsync();

            GameMessage? join = TryDeserialize(joinLine);

            if (join?.Type != "Join" || string.IsNullOrWhiteSpace(join.Name))
            {
                return;
            }

            Player? player;
            string? error;
            bool joined;
            List<Player> players = [];
            List<GamePoint> points = [];

            lock (gameState.Sync)
            {
                joined = gameState.TryAddPlayer(
                    join.Name, out player, out error);

                if (joined)
                {
                    players = gameState.GetPlayers();
                    points = gameState.GetPoints();
                }
            }

            if (!joined)
            {
                var errorMessage = new GameMessage
                {
                    Type = "Error",
                    Name = error
                };

                await SendAsync(JsonSerializer.Serialize(errorMessage));

                return;
            }

            _player = player!;

            Console.WriteLine(
                $"{_player.Name} вошел в игру (цвет {_player.Color})");

            var stateMessage = new GameMessage
            {
                Type = "GameState",
                Players = players,
                Points = points
            };

            await SendAsync(JsonSerializer.Serialize(stateMessage));

            await BroadcastPlayersAsync();

            while (true)
            {
                string? line = await _reader.ReadLineAsync();

                if (string.IsNullOrEmpty(line))
                {
                    if (_reader.EndOfStream)
                    {
                        break;
                    }

                    continue;
                }

                GameMessage? message = TryDeserialize(line);

                if (message?.Type != "PlacePoint")
                {
                    continue;
                }

                if (gameState.TryAddPoint(
                        _player.Id, message.X, message.Y,
                        out GamePoint? point))
                {
                    var pointMessage = new GameMessage
                    {
                        Type = "PointAdded",
                        PlayerId = point!.PlayerId,
                        Color = point.Color,
                        X = point.X,
                        Y = point.Y
                    };

                    Console.WriteLine(
                        $"{_player.Name} поставил точку " +
                        $"({point.X:F2}; {point.Y:F2})");

                    await _server.BroadcastAsync(
                        JsonSerializer.Serialize(pointMessage));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка обработки клиента: {ex.Message}");
        }
        finally
        {
            if (_player is not null)
            {
                gameState.RemovePlayer(_player.Id);
                Console.WriteLine($"{_player.Name} покинул игру");

                await BroadcastPlayersAsync();
            }

            _server.RemoveClient(this);
            Close();
        }
    }

    public void Close()
    {
        _writer.Dispose();
        _reader.Dispose();
        _client.Dispose();
    }

    private async Task BroadcastPlayersAsync()
    {
        var playersMessage = new GameMessage
        {
            Type = "Players",
            Players = _server.GameState.GetPlayers()
        };

        await _server.BroadcastAsync(
            JsonSerializer.Serialize(playersMessage));
    }

    private static GameMessage? TryDeserialize(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<GameMessage>(line);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
