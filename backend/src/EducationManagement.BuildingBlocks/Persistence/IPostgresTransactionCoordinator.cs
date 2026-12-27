using Npgsql;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Opens one PostgreSQL connection/transaction from the shared <see cref="NpgsqlDataSource"/> and
/// enlists participating module DbContexts on that same transaction so every write commits or
/// rolls back together (ADR-003). No distributed transaction or Outbox participates.
/// </summary>
public interface IPostgresTransactionCoordinator
{
    Task<TResult> ExecuteAsync<TResult>(
        Func<IPostgresTransactionScope, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);

    Task ExecuteAsync(
        Func<IPostgresTransactionScope, CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);
}

/// <summary>The connection and transaction shared by every module participating in a workflow.</summary>
public interface IPostgresTransactionScope
{
    NpgsqlConnection Connection { get; }

    NpgsqlTransaction Transaction { get; }
}
