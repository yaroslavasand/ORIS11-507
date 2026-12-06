namespace MyHttpServer.Services;

public interface IEmailService
{
    Task SendMessageAsync(
        string fromName,
        string message,
        CancellationToken cancellationToken = default);
}
