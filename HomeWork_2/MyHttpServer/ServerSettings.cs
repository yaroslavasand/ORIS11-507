namespace MyHttpServer;

public class ServerSettings
{
    public string PublicDirectoryPath { get; set; } = "public";

    public string Domain { get; set; } = "127.0.0.1";

    public int Port { get; set; } = 8888;

    public string Path { get; set; } = "connection";
}
