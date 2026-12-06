using System.Net;
using System.Text.Json;

namespace MyHttpServer.Framework.Configuration;

public sealed class ConfigurationManager
{
    private static readonly Lazy<ConfigurationManager> LazyInstance =
        new(Load);

    public static ConfigurationManager Instance => LazyInstance.Value;

    public ServerSettings Settings { get; }

    private ConfigurationManager(ServerSettings settings)
    {
        Settings = settings;
    }

    private static ConfigurationManager Load()
    {
        string filePath = Path.Combine(
            AppContext.BaseDirectory,
            "settings.json");

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "Файл settings.json не найден.",
                filePath);
        }

        string json = File.ReadAllText(filePath);

        ServerSettings settings =
            JsonSerializer.Deserialize<ServerSettings>(json)
            ?? throw new InvalidDataException(
                "Файл settings.json пуст.");

        if (!IPAddress.TryParse(settings.Host, out IPAddress? address)
            || !IPAddress.IsLoopback(address)
            || address.AddressFamily !=
               System.Net.Sockets.AddressFamily.InterNetwork)
        {
            throw new InvalidDataException(
                "Host должен быть локальным IPv4-адресом, например 127.0.0.1.");
        }

        if (settings.Port is < 1 or > 65535)
        {
            throw new InvalidDataException(
                "Port должен быть числом от 1 до 65535.");
        }

        string path = settings.Path.Trim('/');

        if (path.Length == 0 ||
            path.Split('/').Any(segment =>
                segment.Length == 0 ||
                segment.Any(ch =>
                    !char.IsAsciiLetterOrDigit(ch) &&
                    ch != '-' &&
                    ch != '_')))
        {
            throw new InvalidDataException(
                "Некорректное значение Path в settings.json.");
        }

        if (string.IsNullOrWhiteSpace(settings.PublicDirectoryPath))
        {
            throw new InvalidDataException(
                "PublicDirectoryPath не должен быть пустым.");
        }

        return new ConfigurationManager(settings);
    }
}
