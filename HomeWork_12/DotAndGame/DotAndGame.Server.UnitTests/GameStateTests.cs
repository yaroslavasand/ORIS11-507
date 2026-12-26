using DotAndGame.Shared;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    [TestMethod]
    public void TryAddPlayer_FirstPlayer_GetsFirstPaletteColor()
    {
        var state = new GameState();

        bool added = state.TryAddPlayer(
            "Alex", out Player? player, out _);

        Assert.IsTrue(added);
        Assert.IsNotNull(player);
        Assert.AreEqual("#E74C3C", player.Color);
    }

    [TestMethod]
    public void TryAddPlayer_TwoPlayers_GetDifferentColors()
    {
        var state = new GameState();

        state.TryAddPlayer("Alex", out Player? first, out _);
        state.TryAddPlayer("Maria", out Player? second, out _);

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreNotEqual(first.Color, second.Color);
    }

    [TestMethod]
    public void TryAddPoint_PointKeepsPlayerColor()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? player, out _);

        bool added = state.TryAddPoint(
            player!.Id, 0.25f, 0.4f, out GamePoint? point);

        Assert.IsTrue(added);
        Assert.IsNotNull(point);
        Assert.AreEqual(player.Color, point.Color);
    }

    [TestMethod]
    public void TryAddPoint_PointBelongsToPlayer()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? player, out _);

        state.TryAddPoint(
            player!.Id, 0.25f, 0.4f, out GamePoint? point);

        Assert.IsNotNull(point);
        Assert.AreEqual(player.Id, point.PlayerId);
    }

    [TestMethod]
    public void RemovePlayer_PointsOfDepartedPlayerRemain()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? alex, out _);
        state.TryAddPlayer("Maria", out Player? maria, out _);
        state.TryAddPoint(alex!.Id, 0.1f, 0.1f, out _);
        state.TryAddPoint(maria!.Id, 0.5f, 0.5f, out _);

        state.RemovePlayer(alex.Id);

        List<GamePoint> points = state.GetPoints();
        Assert.AreEqual(2, points.Count);
        Assert.IsTrue(
            points.Any(p => p.PlayerId == alex.Id
                            && p.Color == alex.Color));
    }

    [TestMethod]
    public void RemovePlayer_PointsRemainWhileOthersConnected()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? alex, out _);
        state.TryAddPlayer("Maria", out Player? maria, out _);
        state.TryAddPoint(alex!.Id, 0.1f, 0.1f, out _);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(1, state.GetPlayers().Count);
        Assert.AreEqual(maria!.Id, state.GetPlayers()[0].Id);
        Assert.AreEqual(1, state.GetPoints().Count);
    }

    [TestMethod]
    public void RemovePlayer_LastPlayer_ClearsAllPoints()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? alex, out _);
        state.TryAddPoint(alex!.Id, 0.1f, 0.1f, out _);
        state.TryAddPoint(alex.Id, 0.5f, 0.5f, out _);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(0, state.GetPlayers().Count);
        Assert.AreEqual(0, state.GetPoints().Count);
    }

    [TestMethod]
    public void TryAddPlayer_AfterLastPlayerLeft_NewSessionIsEmpty()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? alex, out _);
        state.TryAddPoint(alex!.Id, 0.1f, 0.1f, out _);
        state.RemovePlayer(alex.Id);

        bool added = state.TryAddPlayer(
            "Ivan", out Player? ivan, out _);

        Assert.IsTrue(added);
        Assert.AreEqual(0, state.GetPoints().Count);
        Assert.AreEqual("#E74C3C", ivan!.Color);
    }

    [TestMethod]
    public void TryAddPlayer_PaletteExhausted_RejectsWithReason()
    {
        var state = new GameState();

        for (int i = 0; i < 6; i++)
        {
            bool added = state.TryAddPlayer(
                $"Player{i}", out _, out _);

            Assert.IsTrue(added);
        }

        bool seventh = state.TryAddPlayer(
            "Late", out Player? rejected, out string? error);

        Assert.IsFalse(seventh);
        Assert.IsNull(rejected);
        Assert.IsFalse(string.IsNullOrWhiteSpace(error));
    }

    [TestMethod]
    public void TryAddPoint_InvalidCoordinates_Rejected()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex", out Player? player, out _);

        bool added = state.TryAddPoint(
            player!.Id, 1.5f, -0.2f, out GamePoint? point);

        Assert.IsFalse(added);
        Assert.IsNull(point);
        Assert.AreEqual(0, state.GetPoints().Count);
    }
}
