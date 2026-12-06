using System.Net;

namespace MyHttpServer.Framework.Handlers;

public abstract class RequestHandler
{
    private RequestHandler? _next;

    public RequestHandler SetNext(RequestHandler next)
    {
        _next = next;
        return next;
    }

    public abstract Task HandleAsync(HttpListenerContext context);

    protected Task HandleNextAsync(HttpListenerContext context)
    {
        return _next?.HandleAsync(context) ?? Task.CompletedTask;
    }
}
