using System.Net;
using System.Text;

namespace MyHttpServer.Framework.Results;

public sealed class HtmlResult : IHttpResult
{
    private readonly string _html;

    public int StatusCode { get; }

    public string ContentType => "text/html; charset=utf-8";

    public HtmlResult(string html, int statusCode = 200)
    {
        _html = html;
        StatusCode = statusCode;
    }

    public byte[] BuildBody()
    {
        return Encoding.UTF8.GetBytes(_html);
    }

    public async Task ExecuteAsync(
        HttpListenerResponse response,
        CancellationToken cancellationToken = default)
    {
        byte[] buffer = BuildBody();

        response.StatusCode = StatusCode;
        response.ContentType = ContentType;
        response.ContentLength64 = buffer.Length;

        await response.OutputStream.WriteAsync(
            buffer,
            cancellationToken);
    }
}
