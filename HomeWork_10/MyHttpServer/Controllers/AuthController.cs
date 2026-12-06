using System.Net;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Services;

namespace MyHttpServer.Controllers;

[Controller]
public sealed class AuthController : BaseController
{
    private readonly IEmailService _emailService;

    public AuthController()
        : this(new EmailService())
    {
    }

    public AuthController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    [Get]
    public IHttpResult LoginPage()
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "static",
            "login-page",
            "login.html");

        return new FileResult(path);
    }

    [Post]
    public IHttpResult Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return Text(
                "Email и пароль не должны быть пустыми.",
                400);
        }

        Console.WriteLine(
            $"Метод запроса: {Context.Request.HttpMethod}");

        Console.WriteLine(
            $"Адрес запроса: {Context.Request.RawUrl}");

        Console.WriteLine($"Email: {email}");
        Console.WriteLine($"Пароль: {password}");

        const string testLogin = "student";
        const string testPassword = "test123";

        if (email != testLogin || password != testPassword)
        {
            return Json(new
            {
                Success = false,
                Message = "Неверный логин или пароль"
            }, 401);
        }

        int userId = 1;

        string sessionId = SessionService.CreateSession(userId);

        var cookie = new Cookie(
            "sessionId",
            sessionId,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddMinutes(30)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Вход выполнен"
        });
    }

    [Post]
    public IHttpResult Logout()
    {
        string? sessionId =
            Context.Request.Cookies["sessionId"]?.Value;

        SessionService.RemoveSession(sessionId);

        var cookie = new Cookie(
            "sessionId",
            string.Empty,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Выход выполнен"
        });
    }

    [Post]
    public async Task<IHttpResult> SendEmail(
        string demoUser,
        string message)
    {
        if (string.IsNullOrWhiteSpace(demoUser) ||
            string.IsNullOrWhiteSpace(message))
        {
            return Json(new
            {
                success = false,
                message = "Заполните обязательные поля."
            }, 400);
        }

        try
        {
            await _emailService.SendMessageAsync(demoUser, message);

            return Json(new
            {
                success = true,
                message = "Сообщение отправлено"
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[AuthController] Ошибка отправки: {ex.Message}");

            return Json(new
            {
                success = false,
                message = "Не удалось отправить сообщение"
            }, 500);
        }
    }
}
