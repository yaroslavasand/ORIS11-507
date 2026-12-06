using System.Net.Mail;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Results;
using MyHttpServer.Services;

namespace MyHttpServer.Controllers;

[Controller]
public sealed class HomeworkController : BaseController
{
    private readonly IEmailService _emailService;

    public HomeworkController()
        : this(new EmailService())
    {
    }

    public HomeworkController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    [Get]
    public async Task<IHttpResult> Send(string to)
    {
        if (string.IsNullOrWhiteSpace(to) ||
            !MailAddress.TryCreate(to, out var recipient))
        {
            return Text(
                "Некорректная почта получателя.",
                400);
        }

        string archivePath =
            Environment.GetEnvironmentVariable("HOMEWORK_ZIP_PATH")
            ?? "";

        try
        {
            Console.WriteLine(
                $"[HomeworkController] Запрос отправки " +
                $"для {recipient.Address}.");

            string result = await _emailService.SendHomeworkAsync(
                recipient.Address,
                archivePath);

            return Text(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[HomeworkController] Ошибка: {ex.Message}");

            return Text(
                "Не удалось подтвердить отправку. " +
                "Проверьте консоль сервера. " +
                "Если сетевая попытка уже начиналась, " +
                "повторная отправка запрещена до перезапуска.",
                500);
        }
    }
}
