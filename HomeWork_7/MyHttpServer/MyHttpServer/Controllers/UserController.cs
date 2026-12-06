using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Controllers;

[Controller]
public class UserController : BaseController
{
    [Get]
    public IHttpResult Profile()
    {
        var user = new
        {
            Name = "Alex",
            Age = 20,
            Email = "alex@example.com",
            IsActive = true
        };

        return Page("User/Profile.html", user);
    }

    [Get]
    public IHttpResult List()
    {
        var model = new
        {
            Users = new[]
            {
                new { Name = "Alex", Age = 20, IsActive = true },
                new { Name = "Ivan", Age = 25, IsActive = false },
                new { Name = "Maria", Age = 22, IsActive = true }
            }
        };

        return Page("User/List.html", model);
    }
}
