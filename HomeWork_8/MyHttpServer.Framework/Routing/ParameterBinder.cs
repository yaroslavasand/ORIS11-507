using System.Globalization;
using System.Reflection;

namespace MyHttpServer.Framework.Routing;

public static class ParameterBinder
{
    public static bool TryCreateArguments(
        MethodInfo method,
        IReadOnlyDictionary<string, string> data,
        out object?[] arguments,
        out string? error)
    {
        ParameterInfo[] parameters = method.GetParameters();
        arguments = new object?[parameters.Length];
        error = null;

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];

            if (!data.TryGetValue(parameter.Name!, out string? value))
            {
                if (parameter.HasDefaultValue)
                {
                    arguments[i] = parameter.DefaultValue;
                    continue;
                }

                error = $"Отсутствует обязательное поле: {parameter.Name}.";
                return false;
            }

            Type targetType =
                Nullable.GetUnderlyingType(parameter.ParameterType) ??
                parameter.ParameterType;

            try
            {
                arguments[i] = targetType == typeof(string)
                    ? value
                    : Convert.ChangeType(
                        value,
                        targetType,
                        CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (
                ex is FormatException ||
                ex is OverflowException ||
                ex is InvalidCastException)
            {
                error = $"Некорректное значение поля: {parameter.Name}.";
                return false;
            }
        }

        return true;
    }
}
