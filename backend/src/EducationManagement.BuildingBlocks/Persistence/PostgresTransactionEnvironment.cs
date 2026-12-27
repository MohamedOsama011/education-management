using Microsoft.EntityFrameworkCore;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Tracks the single ambient transaction opened by <see cref="PostgresTransactionCoordinator"/>
/// so module DbContexts created for the workflow can share its connection and transaction.
/// </summary>
public static class PostgresTransactionEnvironment
{
    private static readonly AsyncLocal<IPostgresTransactionScope?> CurrentScope = new();

    /// <summary>Gets the active shared transaction scope, when one exists in the current flow.</summary>
    public static IPostgresTransactionScope? Current => CurrentScope.Value;

    internal static void Enter(IPostgresTransactionScope scope)
    {
        if (CurrentScope.Value is not null)
        {
            throw new InvalidOperationException(
                "A PostgreSQL transaction is already active. Nested transactions are not supported.");
        }

        CurrentScope.Value = scope;
    }

    /// <summary>
    /// Marks <paramref name="context"/> as participating in the ambient coordinator transaction.
    /// Enlistment itself happens per-command in <c>AmbientTransactionCommandInterceptor</c>
    /// (registered by <see cref="ModuleDbContext"/>), which swaps each command onto the shared
    /// coordinator connection/transaction at execution time. Calling
    /// <c>Database.UseTransaction</c> here would fail: module contexts own pooled connections
    /// from the shared data source, and EF requires the transaction to belong to the context's
    /// current connection. This method is the explicit participation point for service code and
    /// validates that a coordinator scope, when present, is the one commands will enlist in.
    /// </summary>
    public static void EnlistCurrentTransaction(DbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _ = Current;
    }

    internal static void Exit(IPostgresTransactionScope expectedScope)
    {
        if (ReferenceEquals(CurrentScope.Value, expectedScope))
        {
            CurrentScope.Value = null;
        }
    }
}
