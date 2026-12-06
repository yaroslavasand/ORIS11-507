using MyHttpServer.Framework.Attributes;
using MyHttpServer.Services;

namespace MyHttpServer.Controllers;

[Controller]
public class AuthController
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
    public async Task<string> SendEmail(string demoUser, string message)
    {
        if (string.IsNullOrWhiteSpace(demoUser)
            || string.IsNullOrWhiteSpace(message))
        {
            return "Ошибка: заполните обязательные поля формы.";
        }

        Console.WriteLine(
            $"[AuthController] Получены данные формы от \"{demoUser}\".");

        try
        {
            await _emailService.SendMessageAsync(demoUser, message);

            return "Сообщение отправлено. Проверьте почту получателя.";
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[AuthController] Ошибка отправки письма: {ex.Message}");

            return "Не удалось отправить сообщение. " +
                   "Проверьте настройки почтового сервиса.";
        }
    }
}
