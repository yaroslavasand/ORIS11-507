namespace MyHttpServer.Framework.Content;

public static class MimeTypeProvider
{
    private static readonly Dictionary<string, string> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".html"] = "text/html",
            [".htm"] = "text/html",
            [".css"] = "text/css",
            [".js"] = "text/javascript",
            [".json"] = "application/json",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".svg"] = "image/svg+xml",
            [".gif"] = "image/gif",
            [".ico"] = "image/x-icon",
            [".woff"] = "font/woff",
            [".woff2"] = "font/woff2",
            [".pdf"] = "application/pdf",
            [".txt"] = "text/plain"
        };

    public static string GetMimeType(string filePath)
    {
        string extension = Path.GetExtension(filePath);

        return Map.TryGetValue(extension, out string? mimeType)
            ? mimeType
            : "application/octet-stream";
    }
}
