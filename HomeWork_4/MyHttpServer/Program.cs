using MyHttpServer.Framework;
using MyHttpServer.Framework.Handlers;

var loggingHandler = new LoggingHandler();
var staticFilesHandler = new StaticFilesHandler();
var notFoundHandler = new NotFoundHandler();

loggingHandler.SetNext(staticFilesHandler);
staticFilesHandler.SetNext(notFoundHandler);

var server = new HttpServer(loggingHandler);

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
