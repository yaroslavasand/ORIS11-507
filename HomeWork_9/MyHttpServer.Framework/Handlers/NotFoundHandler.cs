using System.Net;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Framework.Handlers;

public sealed class NotFoundHandler : RequestHandler
{
    public override Task HandleAsync(HttpListenerContext context)
    {
        return new TextResult("Страница не найдена.", 404)
            .ExecuteAsync(context.Response);
    }
}
