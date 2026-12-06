using System.Net;
using MyHttpServer.HtmlTemplating;

namespace MyHttpServer.Framework.Results;

public sealed class PageResult : IHttpResult
{
    private readonly string _templatePath;
    private readonly object _model;
    private readonly IHtmlTemplateRenderer _renderer;

    public int StatusCode { get; }

    public PageResult(
        string templatePath,
        object model,
        IHtmlTemplateRenderer renderer,
        int statusCode = 200)
    {
        _templatePath = templatePath;
        _model = model;
        _renderer = renderer;
        StatusCode = statusCode;
    }

    public string Render()
    {
        return _renderer.RenderFromFile(_templatePath, _model);
    }

    public async Task ExecuteAsync(
        HttpListenerResponse response,
        CancellationToken cancellationToken = default)
    {
        string html = Render();

        await new HtmlResult(html, StatusCode)
            .ExecuteAsync(response, cancellationToken);
    }
}
