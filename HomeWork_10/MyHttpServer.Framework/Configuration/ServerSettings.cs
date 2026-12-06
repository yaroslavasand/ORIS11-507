namespace MyHttpServer.Framework.Configuration;

public sealed class ServerSettings
{
    public string Host { get; set; } = "127.0.0.1";

    public int Port { get; set; } = 8888;

    public string Path { get; set; } = "connection";

    public string PublicDirectoryPath { get; set; } = "static";

    public string ConnectionString { get; set; } = "";
}
