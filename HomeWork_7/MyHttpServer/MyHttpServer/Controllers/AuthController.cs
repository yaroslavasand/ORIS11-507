using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Services;

namespace MyHttpServer.Controllers;

[Controller]
public class AuthController : BaseController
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

    [Post]
    public async Task<IHttpResult> SendEmail(
        string demoUser, string message)
    {
        if (string.IsNullOrWhiteSpace(demoUser)
            || string.IsNullOrWhiteSpace(message))
        {
            return Json(new
            {
                success = false,
                message = "Заполните обязательные поля формы."
            }, 400);
        }

        Console.WriteLine(
            $"[AuthController] Получены данные формы от \"{demoUser}\".");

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
                $"[AuthController] Ошибка отправки письма: {ex.Message}");

            return Json(new
            {
                success = false,
                message = "Не удалось отправить сообщение"
            }, 500);
        }
    }
}
