using System.Text.Json;

namespace MyHttpServer.Framework.Configuration;

public sealed class ConfigurationManager
{
    private static readonly Lazy<ConfigurationManager> _instance =
        new(() => new ConfigurationManager());

    private ConfigurationManager()
    {
        string settingsPath = Path.Combine(
            AppContext.BaseDirectory, "settings.json");

        if (!File.Exists(settingsPath))
        {
            throw new FileNotFoundException(
                "Файл settings.json не найден.", settingsPath);
        }

        string json = File.ReadAllText(settingsPath);

        Settings = JsonSerializer.Deserialize<ServerSettings>(json)
                   ?? throw new InvalidOperationException(
                       "Не удалось загрузить настройки сервера.");
    }

    public static ConfigurationManager Instance => _instance.Value;

    public ServerSettings Settings { get; }
}
