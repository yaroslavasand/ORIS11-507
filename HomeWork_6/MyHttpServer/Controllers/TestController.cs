using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Controllers;

[Controller]
public class TestController : BaseController
{
    [Get]
    public IHttpResult Index()
    {
        return Html("<h1>Hello from controller!</h1>");
    }

    [Get]
    public IHttpResult Hello()
    {
        return Html("<h1>Hello World!</h1>");
    }

    [Post]
    public IHttpResult Submit()
    {
        return Text("POST request processed");
    }

    [Get]
    public IHttpResult Details(int id, string name)
    {
        return Text($"ID: {id}, Name: {name}");
    }

    [Get]
    public IHttpResult Info()
    {
        return Json(new
        {
            Id = 1,
            Message = "Hello World!",
            Success = true
        });
    }

    [Get]
    public IHttpResult RequestInfo()
    {
        return Json(new
        {
            method = Context.Request.HttpMethod,
            path = Context.Request.Url?.LocalPath,
            userAgent = Context.Request.Headers["User-Agent"]
        });
    }
}
