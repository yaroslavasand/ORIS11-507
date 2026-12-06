using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace MyHttpServer.Services;

public sealed class EmailService : IEmailService
{
    private static int _sendStarted;

    public async Task<string> SendHomeworkAsync(
        string recipientEmail,
        string archivePath)
    {
        var sender = GetSender(out string appPassword);

        if (!MailboxAddress.TryParse(
                recipientEmail,
                out var recipient))
        {
            throw new ArgumentException(
                "Некорректный адрес получателя.");
        }

        if (string.IsNullOrWhiteSpace(archivePath) ||
            !Path.IsPathFullyQualified(archivePath))
        {
            throw new InvalidOperationException(
                "HOMEWORK_ZIP_PATH должен содержать полный путь к ZIP.");
        }

        if (!Path.GetExtension(archivePath).Equals(
                ".zip",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Нужно указать ZIP-архив с расширением .zip.");
        }

        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException(
                "ZIP-архив не найден. Проверьте HOMEWORK_ZIP_PATH.",
                archivePath);
        }

        using var message = new MimeMessage();

        message.From.Add(
            new MailboxAddress(
                "Сандригайло Ярослава Алексеевна",
                sender.Address));

        message.To.Add(recipient);

        message.Subject =
            "Домашняя работа — Сандригайло Ярослава Алексеевна — 11-507";

        var builder = new BodyBuilder
        {
            TextBody = """
                Здравствуйте!

                Сандригайло Ярослава Алексеевна 11-507, отправляю свою домашнюю работу.

                ZIP-архив с проектом прикреплён к письму.
                """
        };

        builder.Attachments.Add(archivePath);

        message.Body = builder.ToMessageBody();

        if (Interlocked.CompareExchange(
                ref _sendStarted,
                1,
                0) != 0)
        {
            return "Попытка отправки уже выполнялась в этом запуске. " +
                   "Повторная отправка заблокирована до перезапуска.";
        }

        using var client = new SmtpClient();

        client.Timeout = 30_000;

        using var cancellation =
            new CancellationTokenSource(TimeSpan.FromSeconds(90));

        await client.ConnectAsync(
            "smtp.mail.ru",
            465,
            SecureSocketOptions.SslOnConnect,
            cancellation.Token);

        await client.AuthenticateAsync(
            sender.Address,
            appPassword,
            cancellation.Token);

        await client.SendAsync(
            message,
            cancellation.Token);

        Console.WriteLine(
            $"[EmailService] Письмо принято SMTP-сервером " +
            $"для {recipient.Address}.");

        try
        {
            await client.DisconnectAsync(
                true,
                cancellation.Token);
        }
        catch (Exception)
        {
            Console.WriteLine(
                "[EmailService] Ошибка отключения после отправки. " +
                "Письмо уже принято SMTP-сервером.");
        }

        return "Письмо с архивом принято почтовым сервером. " +
               "Проверьте почту получателя и папку «Спам».";
    }

    public async Task SendMessageAsync(
        string fromName,
        string message,
        CancellationToken cancellationToken = default)
    {
        var sender = GetSender(out string appPassword);

        string recipientAddress =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_TO")
            ?? sender.Address;

        if (!MailboxAddress.TryParse(
                recipientAddress,
                out var recipient))
        {
            throw new InvalidOperationException(
                "В HOMEWORK_MAIL_TO задан некорректный адрес получателя.");
        }

        using var mimeMessage = new MimeMessage();

        mimeMessage.From.Add(
            new MailboxAddress(fromName, sender.Address));

        mimeMessage.To.Add(recipient);

        mimeMessage.Subject = "Учебное сообщение с HTTP-сервера";

        mimeMessage.Body = new TextPart("plain")
        {
            Text = $"Пользователь: {fromName}\n\nСообщение:\n{message}"
        };

        using var client = new SmtpClient();

        client.Timeout = 30_000;

        await client.ConnectAsync(
            "smtp.mail.ru",
            465,
            SecureSocketOptions.SslOnConnect,
            cancellationToken);

        await client.AuthenticateAsync(
            sender.Address,
            appPassword,
            cancellationToken);

        await client.SendAsync(mimeMessage, cancellationToken);

        Console.WriteLine(
            $"[EmailService] Учебное письмо отправлено " +
            $"для {recipient.Address}.");

        try
        {
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception)
        {
            Console.WriteLine(
                "[EmailService] Ошибка отключения после отправки. " +
                "Письмо уже принято SMTP-сервером.");
        }
    }

    private static MailboxAddress GetSender(out string appPassword)
    {
        string senderEmail =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_FROM")
            ?? "";

        appPassword =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_PASSWORD")
            ?? "";

        if (!MailboxAddress.TryParse(
                senderEmail,
                out var sender))
        {
            throw new InvalidOperationException(
                "В Rider не задан корректный HOMEWORK_MAIL_FROM.");
        }

        if (string.IsNullOrWhiteSpace(appPassword))
        {
            throw new InvalidOperationException(
                "В Rider не задан HOMEWORK_MAIL_PASSWORD.");
        }

        return sender;
    }
}
