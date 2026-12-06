using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;

namespace MyHttpServer.Controllers;

[Controller]
public sealed class UserController : BaseController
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
                new { Name = "Alex", IsActive = true },
                new { Name = "Maria", IsActive = false },
                new { Name = "Ivan", IsActive = true }
            }
        };

        return Page("User/List.html", model);
    }
}
