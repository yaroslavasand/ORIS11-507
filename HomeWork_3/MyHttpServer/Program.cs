using MyHttpServer;

var server = new HttpServer();

server.Start();

if (!server.IsRunning)
{
    return;
}

while (server.IsRunning)
{
    string? command = Console.ReadLine();

    if (command?.Trim() == "/stop")
    {
        server.Stop();
    }
}
