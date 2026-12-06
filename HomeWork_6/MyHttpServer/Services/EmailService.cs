using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace MyHttpServer.Services;

public sealed class EmailService : IEmailService
{
    public async Task SendMessageAsync(
        string fromName,
        string message,
        CancellationToken cancellationToken = default)
    {
        string senderAddress =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_FROM")
            ?? throw new InvalidOperationException(
                "Не задана переменная окружения HOMEWORK_MAIL_FROM.");

        string appPassword =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_PASSWORD")
            ?? throw new InvalidOperationException(
                "Не задана переменная окружения HOMEWORK_MAIL_PASSWORD.");

        string recipientAddress =
            Environment.GetEnvironmentVariable("HOMEWORK_MAIL_TO")
            ?? senderAddress;

        using var mimeMessage = new MimeMessage();

        mimeMessage.From.Add(
            new MailboxAddress("Учебная форма", senderAddress));

        mimeMessage.To.Add(MailboxAddress.Parse(recipientAddress));

        mimeMessage.Subject = "Сообщение из учебной формы";

        mimeMessage.Body = new TextPart("plain")
        {
            Text = $"От: {fromName}\n\n{message}"
        };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            "smtp.mail.ru",
            465,
            SecureSocketOptions.SslOnConnect,
            cancellationToken);

        await client.AuthenticateAsync(
            senderAddress, appPassword, cancellationToken);

        await client.SendAsync(mimeMessage, cancellationToken);

        await client.DisconnectAsync(true, cancellationToken);

        Console.WriteLine(
            $"[EmailService] Письмо отправлено для {recipientAddress}.");
    }
}
