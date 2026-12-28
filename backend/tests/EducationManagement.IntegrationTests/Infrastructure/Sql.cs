using Npgsql;

namespace EducationManagement.IntegrationTests.Infrastructure;

/// <summary>Small SQL assertion helpers for integration tests (real PostgreSQL only).</summary>
public static class Sql
{
    public static async Task<int> CountAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken = default,
        params object[] values)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildCommand(sql, connection, values);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static async Task<int> ExecuteAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken = default,
        params object[] values)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildCommand(sql, connection, values);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task<T?> ScalarAsync<T>(
        string connectionString,
        string sql,
        CancellationToken cancellationToken = default,
        params object[] values)
        where T : class
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildCommand(sql, connection, values);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result as T;
    }

    private static NpgsqlCommand BuildCommand(string sql, NpgsqlConnection connection, object[] values)
    {
        var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < values.Length; i++)
        {
            command.Parameters.AddWithValue($"p{i + 1}", values[i]);
        }

        return command;
    }
}
