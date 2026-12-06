using System.Globalization;
using System.Reflection;
using Microsoft.Data.SqlClient;
using MyHttpServer.ORM.Builders;

namespace MyHttpServer.ORM;

public sealed class OrmContext : IOrmContext
{
    private readonly string _connectionString;

    public OrmContext(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            connectionString);

        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildSelectAll(tableName);

        return await QueryAsync<T>(query, cancellationToken);
    }

    public async Task<T?> GetByIdAsync<T>(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildSelectById(tableName, id);

        IReadOnlyList<T> result =
            await QueryAsync<T>(query, cancellationToken);

        return result.Count > 0 ? result[0] : null;
    }

    public async Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildInsert(tableName, entity);

        return await ExecuteNonQueryAsync(
            query,
            cancellationToken);
    }

    public async Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildUpdate(tableName, id, entity);

        return await ExecuteNonQueryAsync(
            query,
            cancellationToken);
    }

    public async Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildDelete(tableName, id);

        return await ExecuteNonQueryAsync(
            query,
            cancellationToken);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(
        SqlQueryBuilder.SqlQuery query,
        CancellationToken cancellationToken)
        where T : class, new()
    {
        var result = new List<T>();

        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            new SqlCommand(query.Query, connection);

        AddParameters(command, query.Parameters);

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        PropertyInfo[] properties = typeof(T)
            .GetProperties(
                BindingFlags.Public | BindingFlags.Instance)
            .Where(property =>
                property.CanWrite &&
                property.SetMethod?.IsPublic == true)
            .ToArray();

        var columns = new Dictionary<string, int>(
            StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < reader.FieldCount; index++)
        {
            columns[reader.GetName(index)] = index;
        }

        while (await reader.ReadAsync(cancellationToken))
        {
            T entity = new();

            foreach (PropertyInfo property in properties)
            {
                if (!columns.TryGetValue(
                        property.Name,
                        out int ordinal))
                {
                    continue;
                }

                if (await reader.IsDBNullAsync(
                        ordinal,
                        cancellationToken))
                {
                    if (!property.PropertyType.IsValueType ||
                        Nullable.GetUnderlyingType(
                            property.PropertyType) is not null)
                    {
                        property.SetValue(entity, null);
                    }

                    continue;
                }

                object value = reader.GetValue(ordinal);

                Type targetType =
                    Nullable.GetUnderlyingType(
                        property.PropertyType)
                    ?? property.PropertyType;

                object convertedValue =
                    targetType.IsInstanceOfType(value)
                        ? value
                        : targetType.IsEnum
                            ? Enum.ToObject(targetType, value)
                            : Convert.ChangeType(
                                value,
                                targetType,
                                CultureInfo.InvariantCulture);

                property.SetValue(entity, convertedValue);
            }

            result.Add(entity);
        }

        return result;
    }

    private async Task<int> ExecuteNonQueryAsync(
        SqlQueryBuilder.SqlQuery query,
        CancellationToken cancellationToken)
    {
        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command =
            new SqlCommand(query.Query, connection);

        AddParameters(command, query.Parameters);

        return await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    private static void AddParameters(
        SqlCommand command,
        IReadOnlyDictionary<string, object?> parameters)
    {
        foreach (KeyValuePair<string, object?> parameter
            in parameters)
        {
            command.Parameters.AddWithValue(
                parameter.Key,
                parameter.Value ?? DBNull.Value);
        }
    }
}
