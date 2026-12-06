using System.Collections;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace MyHttpServer.HtmlTemplating;

public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer
{
    private const string IfOpen = "$if(";
    private const string IfClose = "$endif";
    private const string ElseToken = "$else";
    private const string ForeachOpen = "$foreach(";
    private const string ForeachClose = "$endfor";

    private static readonly Regex VariablePattern = new(
        @"\$\{(?<path>[A-Za-z_][A-Za-z0-9_.]*)\}",
        RegexOptions.Compiled);

    private static readonly Regex ForeachHeaderPattern = new(
        @"^var\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s+in\s+(?<collection>[A-Za-z_][A-Za-z0-9_.]*)$",
        RegexOptions.Compiled);

    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(htmlTemplate);
        ArgumentNullException.ThrowIfNull(dataModel);

        return RenderSegment(htmlTemplate, new RenderScope(dataModel));
    }

    public string RenderFromFile(string filePath, object dataModel)
    {
        string template = File.ReadAllText(filePath);

        return RenderFromString(template, dataModel);
    }

    public string RenderToFile(
        string inputFilePath,
        string outputFilePath,
        object dataModel)
    {
        string result = RenderFromFile(inputFilePath, dataModel);

        File.WriteAllText(outputFilePath, result);

        return result;
    }

    private static string RenderSegment(string template, RenderScope scope)
    {
        var builder = new StringBuilder();
        int position = 0;

        while (position < template.Length)
        {
            int ifIndex = template.IndexOf(IfOpen, position, StringComparison.Ordinal);
            int foreachIndex = template.IndexOf(ForeachOpen, position, StringComparison.Ordinal);

            int nextIndex;
            bool isForeach;

            if (ifIndex < 0)
            {
                nextIndex = foreachIndex;
                isForeach = true;
            }
            else if (foreachIndex < 0)
            {
                nextIndex = ifIndex;
                isForeach = false;
            }
            else
            {
                nextIndex = Math.Min(ifIndex, foreachIndex);
                isForeach = foreachIndex < ifIndex;
            }

            if (nextIndex < 0)
            {
                builder.Append(SubstituteVariables(template[position..], scope));
                break;
            }

            builder.Append(SubstituteVariables(template[position..nextIndex], scope));

            if (isForeach)
            {
                position = RenderForeach(template, nextIndex, scope, builder);
            }
            else
            {
                position = RenderIf(template, nextIndex, scope, builder);
            }
        }

        return builder.ToString();
    }

    private static int RenderForeach(
        string template,
        int openIndex,
        RenderScope scope,
        StringBuilder builder)
    {
        int closeParen = template.IndexOf(')', openIndex + ForeachOpen.Length);

        if (closeParen < 0)
        {
            throw new TemplateException(
                "Некорректная конструкция $foreach: отсутствует закрывающая скобка.");
        }

        string header = template[(openIndex + ForeachOpen.Length)..closeParen].Trim();

        Match headerMatch = ForeachHeaderPattern.Match(header);

        if (!headerMatch.Success)
        {
            throw new TemplateException(
                $"Некорректная конструкция $foreach: \"{header}\". " +
                "Ожидается формат $foreach(var item in Items).");
        }

        string variableName = headerMatch.Groups["name"].Value;
        string collectionPath = headerMatch.Groups["collection"].Value;

        int bodyStart = closeParen + 1;
        int bodyEnd = FindMatchingClose(template, bodyStart, ForeachOpen, ForeachClose);
        string body = template[bodyStart..bodyEnd];

        object? collection = scope.Resolve(collectionPath);

        if (collection is IEnumerable enumerable and not string)
        {
            foreach (object? item in enumerable)
            {
                RenderScope childScope = scope.CreateChild(variableName, item);
                builder.Append(RenderSegment(body, childScope));
            }
        }
        else if (collection is not null)
        {
            throw new TemplateException(
                $"Свойство \"{collectionPath}\" не является коллекцией.");
        }

        return bodyEnd + ForeachClose.Length;
    }

    private static int RenderIf(
        string template,
        int openIndex,
        RenderScope scope,
        StringBuilder builder)
    {
        int closeParen = template.IndexOf(')', openIndex + IfOpen.Length);

        if (closeParen < 0)
        {
            throw new TemplateException(
                "Некорректная конструкция $if: отсутствует закрывающая скобка.");
        }

        string conditionPath = template[(openIndex + IfOpen.Length)..closeParen].Trim();

        int bodyStart = closeParen + 1;
        int bodyEnd = FindMatchingClose(template, bodyStart, IfOpen, IfClose);
        string body = template[bodyStart..bodyEnd];

        string ifBody = body;
        string? elseBody = null;

        int elseIndex = FindTopLevelElse(body);

        if (elseIndex >= 0)
        {
            ifBody = body[..elseIndex];
            elseBody = body[(elseIndex + ElseToken.Length)..];
        }

        object? conditionValue = scope.Resolve(conditionPath);

        bool condition = conditionValue switch
        {
            null => false,
            bool flag => flag,
            _ => throw new TemplateException(
                $"Свойство \"{conditionPath}\" не является логическим значением.")
        };

        if (condition)
        {
            builder.Append(RenderSegment(ifBody, scope));
        }
        else if (elseBody is not null)
        {
            builder.Append(RenderSegment(elseBody, scope));
        }

        return bodyEnd + IfClose.Length;
    }

    private static int FindMatchingClose(
        string template,
        int fromIndex,
        string openToken,
        string closeToken)
    {
        int depth = 1;
        int position = fromIndex;

        while (position < template.Length)
        {
            int openIndex = template.IndexOf(openToken, position, StringComparison.Ordinal);
            int closeIndex = template.IndexOf(closeToken, position, StringComparison.Ordinal);

            if (closeIndex < 0)
            {
                throw new TemplateException(
                    $"Отсутствует закрывающая конструкция {closeToken}.");
            }

            if (openIndex >= 0 && openIndex < closeIndex)
            {
                depth++;
                position = openIndex + openToken.Length;
            }
            else
            {
                depth--;

                if (depth == 0)
                {
                    return closeIndex;
                }

                position = closeIndex + closeToken.Length;
            }
        }

        throw new TemplateException(
            $"Отсутствует закрывающая конструкция {closeToken}.");
    }

    private static int FindTopLevelElse(string body)
    {
        int depth = 0;
        int position = 0;

        while (position < body.Length)
        {
            int ifIndex = body.IndexOf(IfOpen, position, StringComparison.Ordinal);
            int endifIndex = body.IndexOf(IfClose, position, StringComparison.Ordinal);
            int elseIndex = body.IndexOf(ElseToken, position, StringComparison.Ordinal);

            if (ifIndex >= 0 &&
                (endifIndex < 0 || ifIndex < endifIndex) &&
                (elseIndex < 0 || ifIndex < elseIndex))
            {
                depth++;
                position = ifIndex + IfOpen.Length;
                continue;
            }

            if (endifIndex >= 0 &&
                (elseIndex < 0 || endifIndex < elseIndex))
            {
                depth--;
                position = endifIndex + IfClose.Length;
                continue;
            }

            if (elseIndex < 0)
            {
                return -1;
            }

            if (depth == 0)
            {
                return elseIndex;
            }

            position = elseIndex + ElseToken.Length;
        }

        return -1;
    }

    private static string SubstituteVariables(string text, RenderScope scope)
    {
        return VariablePattern.Replace(text, match =>
        {
            object? value = scope.Resolve(match.Groups["path"].Value);
            return HtmlEncoder.Default.Encode(value?.ToString() ?? string.Empty);
        });
    }

    private sealed class RenderScope
    {
        private readonly object _model;
        private readonly Dictionary<string, object?> _variables;

        public RenderScope(object model)
        {
            _model = model;
            _variables = new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        private RenderScope(
            object model,
            Dictionary<string, object?> variables)
        {
            _model = model;
            _variables = variables;
        }

        public RenderScope CreateChild(string name, object? value)
        {
            var variables = new Dictionary<string, object?>(
                _variables,
                StringComparer.Ordinal)
            {
                [name] = value
            };

            return new RenderScope(_model, variables);
        }

        public object? Resolve(string path)
        {
            string[] segments = path.Split('.');

            object? current = _variables.TryGetValue(segments[0], out object? variable)
                ? variable
                : GetPropertyValue(_model, segments[0]);

            for (int i = 1; i < segments.Length; i++)
            {
                if (current is null)
                {
                    throw new TemplateException(
                        $"Невозможно получить \"{segments[i]}\": " +
                        $"объект \"{segments[i - 1]}\" равен null.");
                }

                current = GetPropertyValue(current, segments[i]);
            }

            return current;
        }

        private static object? GetPropertyValue(object target, string name)
        {
            PropertyInfo? property = target.GetType().GetProperty(
                name,
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.IgnoreCase);

            if (property is null)
            {
                throw new TemplateException(
                    $"Свойство \"{name}\" не найдено в модели данных.");
            }

            return property.GetValue(target);
        }
    }
}
