using Npgsql;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Default ADR-003 coordinator over the shared <see cref="NpgsqlDataSource"/>.
/// </summary>
public sealed class PostgresTransactionCoordinator(NpgsqlDataSource dataSource) : IPostgresTransactionCoordinator
{
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<IPostgresTransactionScope, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var scope = new TransactionScope(connection, (NpgsqlTransaction)transaction);

        PostgresTransactionEnvironment.Enter(scope);
        try
        {
            var result = await operation(scope, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception rollbackException)
            {
                // Preserve the original failure; a broken connection releases the transaction
                // and the deployment/request fails visibly instead of committing partial state.
                _ = rollbackException;
            }

            throw;
        }
        finally
        {
            PostgresTransactionEnvironment.Exit(scope);
        }
    }

    public async Task ExecuteAsync(
        Func<IPostgresTransactionScope, CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await ExecuteAsync<object?>(
            async (scope, token) =>
            {
                await operation(scope, token).ConfigureAwait(false);
                return null;
            },
            cancellationToken).ConfigureAwait(false);
    }

    private sealed class TransactionScope(NpgsqlConnection connection, NpgsqlTransaction transaction)
        : IPostgresTransactionScope
    {
        public NpgsqlConnection Connection { get; } = connection;

        public NpgsqlTransaction Transaction { get; } = transaction;
    }
}
