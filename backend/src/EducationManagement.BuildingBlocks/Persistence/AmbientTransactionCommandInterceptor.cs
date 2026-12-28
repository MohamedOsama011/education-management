using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EducationManagement.BuildingBlocks.Persistence;

/// <summary>
/// Executes EF commands on the shared ADR-003 transaction when the context was created before
/// or outside the coordinator scope.
/// </summary>
internal sealed class AmbientTransactionCommandInterceptor : DbCommandInterceptor
{
    public static AmbientTransactionCommandInterceptor Instance { get; } = new();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Enlist(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Enlist(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        Enlist(command);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Enlist(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        Enlist(command);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Enlist(command);
        return ValueTask.FromResult(result);
    }

    private static void Enlist(DbCommand command)
    {
        var ambient = PostgresTransactionEnvironment.Current;
        if (ambient is null)
        {
            return;
        }

        if (!ReferenceEquals(command.Connection, ambient.Connection))
        {
            command.Connection = ambient.Connection;
        }

        if (!ReferenceEquals(command.Transaction, ambient.Transaction))
        {
            command.Transaction = ambient.Transaction;
        }
    }
}
