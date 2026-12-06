using System.Net;
using System.Text;

namespace MyHttpServer.Framework.Results;

public sealed class TextResult : IHttpResult
{
    private readonly string _text;

    public int StatusCode { get; }

    public string ContentType => "text/plain; charset=utf-8";

    public TextResult(string text, int statusCode = 200)
    {
        _text = text;
        StatusCode = statusCode;
    }

    public byte[] BuildBody()
    {
        return Encoding.UTF8.GetBytes(_text);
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
