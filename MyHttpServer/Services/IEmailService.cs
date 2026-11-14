namespace MyHttpServer.Services;

public interface IEmailService
{
    Task<string> SendHomeworkAsync(
        string recipientEmail,
        string archivePath);

    Task SendMessageAsync(
        string fromName,
        string message,
        CancellationToken cancellationToken = default);
}
