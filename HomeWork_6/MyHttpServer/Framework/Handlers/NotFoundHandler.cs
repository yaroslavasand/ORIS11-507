using System.Net;
using System.Text;

namespace MyHttpServer.Framework.Handlers;

public class NotFoundHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        const string notFoundPage =
            "<!DOCTYPE html><html><body><h1>404 Not Found</h1></body></html>";

        byte[] buffer = Encoding.UTF8.GetBytes(notFoundPage);

        context.Response.StatusCode = 404;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        context.Response.Headers["Server"] = "MyHttpServer/1.0";

        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();

        Console.WriteLine(
            $"Ресурс не найден: {context.Request.Url?.LocalPath} (404)");
    }
}
