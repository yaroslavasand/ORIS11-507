using System.Net;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Results;
using MyHttpServer.HtmlTemplating;

namespace MyHttpServer.Framework.Controllers;

public abstract class BaseController
{
    private static readonly IHtmlTemplateRenderer Renderer =
        new HtmlTemplateRenderer();

    private HttpListenerContext? _context;

    protected HttpListenerContext Context =>
        _context ?? throw new InvalidOperationException(
            "Контекст не установлен для контроллера.");

    protected IUserSessionService SessionService { get; private set; }
        = null!;

    public void Initialize(
        HttpListenerContext context,
        IUserSessionService sessionService)
    {
        _context = context;
        SessionService = sessionService;
    }

    protected IHttpResult Html(string html, int statusCode = 200)
    {
        return new HtmlResult(html, statusCode);
    }

    protected IHttpResult Json(object data, int statusCode = 200)
    {
        return new JsonResult(data, statusCode);
    }

    protected IHttpResult Text(string text, int statusCode = 200)
    {
        return new TextResult(text, statusCode);
    }

    protected IHttpResult Page(string templatePath, object model)
    {
        string fullPath = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            templatePath.Replace('/', Path.DirectorySeparatorChar));

        return new PageResult(fullPath, model, Renderer);
    }
}
