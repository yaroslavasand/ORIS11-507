using System.Net;

namespace MyHttpServer.Framework.Handlers;

public abstract class RequestHandler
{
    protected RequestHandler? Next { get; private set; }

    public void SetNext(RequestHandler next)
    {
        Next = next;
    }

    public abstract Task HandleAsync(HttpListenerContext context);

    protected async Task HandleNextAsync(HttpListenerContext context)
    {
        if (Next is not null)
        {
            await Next.HandleAsync(context);
        }
    }
}
