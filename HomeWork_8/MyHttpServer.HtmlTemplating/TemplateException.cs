namespace MyHttpServer.HtmlTemplating;

public sealed class TemplateException : Exception
{
    public TemplateException(string message)
        : base(message)
    {
    }
}
