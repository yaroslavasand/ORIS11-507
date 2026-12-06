using System.Net;
using MyHttpServer.Framework.Content;

namespace MyHttpServer.Framework.Results;

public sealed class FileResult : IHttpResult
{
    private const int BufferSize = 81920;

    private readonly string _filePath;

    public int StatusCode { get; }

    public string ContentType { get; }

    public FileResult(string filePath, int statusCode = 200)
    {
        _filePath = filePath;
        StatusCode = statusCode;
        ContentType = MimeTypeProvider.GetMimeType(filePath);
    }

    public async Task ExecuteAsync(
        HttpListenerResponse response,
        CancellationToken cancellationToken = default)
    {
        response.StatusCode = StatusCode;
        response.ContentType = ContentType;
        response.ContentLength64 = new FileInfo(_filePath).Length;

        await using var stream = new FileStream(
            _filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        await stream.CopyToAsync(
            response.OutputStream,
            cancellationToken);
    }
}
