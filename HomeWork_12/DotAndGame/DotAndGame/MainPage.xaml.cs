using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly GameFieldDrawable _gameField = new();

    private TcpGameClient? _client;

    public ObservableCollection<Player> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        PlayersCollectionView.ItemsSource = Players;
        GameGraphicsView.Drawable = _gameField;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string userName = UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlert(
                "Ошибка",
                "Введите имя пользователя",
                "ОК");

            return;
        }

        var client = new TcpGameClient();
        client.MessageReceived += OnMessageReceived;
        client.Disconnected += OnDisconnected;

        try
        {
            await client.ConnectAsync("127.0.0.1", 8888, userName);

            _client = client;

            UserNameLabel.Text = $"Игрок: {userName}";

            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            client.Dispose();

            await DisplayAlert(
                "Ошибка подключения",
                ex.Message,
                "ОК");
        }
    }

    private async void GameGraphicsView_StartInteraction(
        object sender,
        TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _client is null)
        {
            return;
        }

        PointF touch = e.Touches[0];

        if (GameGraphicsView.Width <= 0 || GameGraphicsView.Height <= 0)
        {
            return;
        }

        float x = (float)(touch.X / GameGraphicsView.Width);
        float y = (float)(touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1)
        {
            return;
        }

        try
        {
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Ошибка отправки",
                ex.Message,
                "ОК");
        }
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (message.Type)
            {
                case "GameState":
                    ReplacePlayers(message.Players);
                    ReplacePoints(message.Points);
                    break;

                case "Players":
                    ReplacePlayers(message.Players);
                    break;

                case "PointAdded":
                    _gameField.Points.Add(new GamePoint
                    {
                        X = message.X,
                        Y = message.Y,
                        PlayerId = message.PlayerId ?? string.Empty,
                        Color = message.Color ?? string.Empty
                    });

                    GameGraphicsView.Invalidate();
                    break;

                case "Error":
                    _ = DisplayAlert(
                        "Сервер отклонил подключение",
                        message.Name ?? "Неизвестная причина.",
                        "ОК");
                    break;
            }
        });
    }

    private void OnDisconnected()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            bool wasInGame = GameLayout.IsVisible;

            _client?.Dispose();
            _client = null;

            Players.Clear();
            _gameField.Points.Clear();

            GameLayout.IsVisible = false;
            LoginLayout.IsVisible = true;

            if (wasInGame)
            {
                await DisplayAlert(
                    "Соединение потеряно",
                    "Соединение с сервером прервано.",
                    "ОК");
            }
        });
    }

    private void ReplacePlayers(List<Player>? players)
    {
        Players.Clear();

        foreach (Player player in players ?? [])
        {
            Players.Add(player);
        }
    }

    private void ReplacePoints(List<GamePoint>? points)
    {
        _gameField.Points.Clear();

        foreach (GamePoint point in points ?? [])
        {
            _gameField.Points.Add(point);
        }

        GameGraphicsView.Invalidate();
    }
}
