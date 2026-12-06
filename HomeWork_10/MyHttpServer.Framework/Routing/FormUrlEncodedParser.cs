using System.Text;

namespace MyHttpServer.Framework.Routing;

public static class FormUrlEncodedParser
{
    public static Dictionary<string, string> Parse(string text)
    {
        var result = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrEmpty(text))
        {
            return result;
        }

        foreach (string pair in text.Split('&'))
        {
            if (pair.Length == 0)
            {
                continue;
            }

            int separatorIndex = pair.IndexOf('=');

            string key = separatorIndex < 0
                ? pair
                : pair[..separatorIndex];

            string value = separatorIndex < 0
                ? ""
                : pair[(separatorIndex + 1)..];

            result[UrlDecode(key)] = UrlDecode(value);
        }

        return result;
    }

    private static string UrlDecode(string value)
    {
        if (!value.Contains('%') && !value.Contains('+'))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        var bytes = new List<byte>(value.Length);

        void FlushBytes()
        {
            if (bytes.Count > 0)
            {
                builder.Append(Encoding.UTF8.GetString(bytes.ToArray()));
                bytes.Clear();
            }
        }

        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];

            if (ch == '+')
            {
                FlushBytes();
                builder.Append(' ');
                continue;
            }

            if (ch == '%' &&
                i + 2 < value.Length &&
                TryParseHex(value[i + 1], value[i + 2], out byte decoded))
            {
                bytes.Add(decoded);
                i += 2;
                continue;
            }

            FlushBytes();
            builder.Append(ch);
        }

        FlushBytes();

        return builder.ToString();
    }

    private static bool TryParseHex(
        char high,
        char low,
        out byte value)
    {
        int highDigit = GetHexDigit(high);
        int lowDigit = GetHexDigit(low);

        if (highDigit < 0 || lowDigit < 0)
        {
            value = 0;
            return false;
        }

        value = (byte)((highDigit << 4) | lowDigit);
        return true;
    }

    private static int GetHexDigit(char ch)
    {
        return ch switch
        {
            >= '0' and <= '9' => ch - '0',
            >= 'a' and <= 'f' => ch - 'a' + 10,
            >= 'A' and <= 'F' => ch - 'A' + 10,
            _ => -1
        };
    }
}
