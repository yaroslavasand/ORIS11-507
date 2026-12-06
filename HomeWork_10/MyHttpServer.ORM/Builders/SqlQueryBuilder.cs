using System.Reflection;
using System.Text.RegularExpressions;

namespace MyHttpServer.ORM.Builders;

public static class SqlQueryBuilder
{
    public record SqlQuery(
        string Query,
        IReadOnlyDictionary<string, object?> Parameters);

    public static SqlQuery BuildSelectAll(string tableName)
    {
        string safeTableName = EscapeIdentifier(tableName);
        string sql = $"SELECT * FROM {safeTableName}";

        return new SqlQuery(
            sql,
            new Dictionary<string, object?>());
    }

    public static SqlQuery BuildSelectById(string tableName, int id)
    {
        string safeTableName = EscapeIdentifier(tableName);
        string safeIdColumn = EscapeIdentifier("Id");
        string sql =
            $"SELECT * FROM {safeTableName} " +
            $"WHERE {safeIdColumn} = @Id";

        return new SqlQuery(
            sql,
            new Dictionary<string, object?> { ["@Id"] = id });
    }

    public static SqlQuery BuildInsert<T>(string tableName, T entity)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        string safeTableName = EscapeIdentifier(tableName);

        PropertyInfo[] insertProperties = GetWritableProperties(
                typeof(T))
            .Where(property => property.Name != "Id")
            .ToArray();

        if (insertProperties.Length == 0)
        {
            throw new InvalidOperationException(
                $"У модели {typeof(T).Name} " +
                "нет свойств для вставки.");
        }

        string columns = string.Join(
            ", ",
            insertProperties.Select(
                property => EscapeIdentifier(property.Name)));

        string parameters = string.Join(
            ", ",
            insertProperties.Select(
                property => $"@{property.Name}"));

        string sql =
            $"INSERT INTO {safeTableName} ({columns}) " +
            $"VALUES ({parameters})";

        return new SqlQuery(
            sql,
            ToParameters(insertProperties, entity));
    }

    public static SqlQuery BuildUpdate<T>(
        string tableName,
        int id,
        T entity)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        string safeTableName = EscapeIdentifier(tableName);

        PropertyInfo[] updateProperties = GetWritableProperties(
                typeof(T))
            .Where(property => property.Name != "Id")
            .ToArray();

        if (updateProperties.Length == 0)
        {
            throw new InvalidOperationException(
                $"У модели {typeof(T).Name} " +
                "нет свойств для обновления.");
        }

        string setColumns = string.Join(
            ", ",
            updateProperties.Select(property =>
                $"{EscapeIdentifier(property.Name)} " +
                $"= @{property.Name}"));

        string safeIdColumn = EscapeIdentifier("Id");
        string sql =
            $"UPDATE {safeTableName} SET {setColumns} " +
            $"WHERE {safeIdColumn} = @Id";

        var parameterDictionary = new Dictionary<string, object?>(
            ToParameters(updateProperties, entity))
        {
            ["@Id"] = id
        };

        return new SqlQuery(sql, parameterDictionary);
    }

    public static SqlQuery BuildDelete(string tableName, int id)
    {
        string safeTableName = EscapeIdentifier(tableName);
        string safeIdColumn = EscapeIdentifier("Id");
        string sql =
            $"DELETE FROM {safeTableName} " +
            $"WHERE {safeIdColumn} = @Id";

        return new SqlQuery(
            sql,
            new Dictionary<string, object?> { ["@Id"] = id });
    }

    public static string EscapeIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) ||
            !Regex.IsMatch(
                identifier,
                @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new ArgumentException(
                "Недопустимое имя SQL-идентификатора.",
                nameof(identifier));
        }

        return $"[{identifier}]";
    }

    private static PropertyInfo[] GetWritableProperties(Type type)
    {
        return type
            .GetProperties(
                BindingFlags.Public | BindingFlags.Instance)
            .Where(property =>
                property.CanWrite &&
                property.SetMethod?.IsPublic == true)
            .ToArray();
    }

    private static Dictionary<string, object?> ToParameters(
        PropertyInfo[] properties,
        object entity)
    {
        var parameters =
            new Dictionary<string, object?>(properties.Length);

        foreach (PropertyInfo property in properties)
        {
            parameters[$"@{property.Name}"] =
                property.GetValue(entity);
        }

        return parameters;
    }
}
