using System.Net;

namespace MyHttpServer.Framework.Handlers;

public class LoggingHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        Console.WriteLine(
            $"Получен запрос: {context.Request.HttpMethod} {context.Request.Url?.LocalPath}");

        await HandleNextAsync(context);
    }
}
