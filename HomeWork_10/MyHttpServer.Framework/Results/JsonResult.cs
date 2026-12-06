using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace MyHttpServer.Framework.Results;

public sealed class JsonResult : IHttpResult
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly object _data;

    public int StatusCode { get; }

    public string ContentType => "application/json; charset=utf-8";

    public JsonResult(object data, int statusCode = 200)
    {
        _data = data;
        StatusCode = statusCode;
    }

    public byte[] BuildBody()
    {
        return JsonSerializer.SerializeToUtf8Bytes(_data, Options);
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
