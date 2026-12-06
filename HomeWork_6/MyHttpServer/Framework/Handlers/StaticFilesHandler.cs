using System.Net;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.Content;

namespace MyHttpServer.Framework.Handlers;

public class StaticFilesHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        ServerSettings settings = ConfigurationManager.Instance.Settings;

        string staticRootPath = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory,
                settings.PublicDirectoryPath));

        string urlPathPrefix = "/" + settings.Path.Trim('/');

        string rawPath = context.Request.Url?.LocalPath ?? "/";

        string relativePath = rawPath;

        if (relativePath.StartsWith(urlPathPrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            relativePath = relativePath[urlPathPrefix.Length..];
        }

        if (relativePath.EndsWith('/'))
        {
            relativePath += "index.html";
        }

        relativePath = Uri.UnescapeDataString(relativePath.TrimStart('/'));

        string filePath = Path.GetFullPath(
            Path.Combine(staticRootPath,
                relativePath.Replace('/', Path.DirectorySeparatorChar)));

        if (!filePath.StartsWith(staticRootPath,
                StringComparison.OrdinalIgnoreCase)
            || !File.Exists(filePath))
        {
            await HandleNextAsync(context);
            return;
        }

        try
        {
            string mimeType = MimeTypeProvider.GetMimeType(filePath);

            context.Response.StatusCode = 200;
            context.Response.ContentType = mimeType.StartsWith("text/")
                ? $"{mimeType}; charset=utf-8"
                : mimeType;
            context.Response.ContentLength64 =
                new FileInfo(filePath).Length;
            context.Response.Headers["Server"] = "MyHttpServer/1.0";

            await using (FileStream fileStream =
                         new(filePath, FileMode.Open, FileAccess.Read,
                             FileShare.Read))
            {
                await fileStream.CopyToAsync(
                    context.Response.OutputStream);
            }

            context.Response.Close();

            Console.WriteLine(
                $"Отправлен файл: {relativePath} ({mimeType})");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Ошибка при отправке файла: {ex.Message}");

            context.Response.Abort();
        }
    }
}
