using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Models;
using MyHttpServer.ORM;

namespace MyHttpServer.Controllers;

[Controller]
public sealed class UserController : BaseController
{
    [Get]
    [Authorize]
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
    public async Task<IHttpResult> List()
    {
        string connectionString = ConfigurationManager
            .Instance
            .Settings
            .ConnectionString;

        IOrmContext orm = new OrmContext(connectionString);

        IReadOnlyList<User> users =
            await orm.GetAllAsync<User>("Users");

        return Page("User/List.html", new
        {
            Users = users
        });
    }
}
