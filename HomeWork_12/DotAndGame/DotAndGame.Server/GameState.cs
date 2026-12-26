using DotAndGame.Shared;

namespace DotAndGame.Server;

public class GameState
{
    private static readonly string[] Palette =
    [
        "#E74C3C",
        "#3498DB",
        "#2ECC71",
        "#9B59B6",
        "#F39C12",
        "#1ABC9C"
    ];

    private readonly List<Player> _players = new();
    private readonly List<GamePoint> _points = new();

    public object Sync { get; } = new();

    public bool TryAddPlayer(
        string name,
        out Player? player,
        out string? error)
    {
        lock (Sync)
        {
            string? color = Palette.FirstOrDefault(
                c => _players.All(p => p.Color != c));

            if (color is null)
            {
                player = null;
                error = "Все цвета заняты. Попробуйте подключиться позже.";
                return false;
            }

            player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Color = color
            };

            _players.Add(player);
            error = null;
            return true;
        }
    }

    public bool TryAddPoint(
        string playerId,
        float x,
        float y,
        out GamePoint? point)
    {
        lock (Sync)
        {
            point = null;

            if (!float.IsFinite(x) || !float.IsFinite(y)
                || x < 0 || x > 1 || y < 0 || y > 1)
            {
                return false;
            }

            Player? owner = _players.FirstOrDefault(
                p => p.Id == playerId);

            if (owner is null)
            {
                return false;
            }

            point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = owner.Id,
                Color = owner.Color
            };

            _points.Add(point);
            return true;
        }
    }

    public void RemovePlayer(string playerId)
    {
        lock (Sync)
        {
            _players.RemoveAll(p => p.Id == playerId);

            if (_players.Count == 0)
            {
                _points.Clear();
            }
        }
    }

    public List<Player> GetPlayers()
    {
        lock (Sync)
        {
            return _players.ToList();
        }
    }

    public List<GamePoint> GetPoints()
    {
        lock (Sync)
        {
            return _points.ToList();
        }
    }
}
