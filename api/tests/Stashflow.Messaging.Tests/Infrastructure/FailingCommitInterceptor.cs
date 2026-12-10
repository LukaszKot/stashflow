using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Stashflow.Messaging.Tests.Infrastructure;

internal sealed class FailingCommitInterceptor : DbTransactionInterceptor
{
    public bool Armed { get; set; }

    public override InterceptionResult TransactionCommitting(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result) =>
        Armed ? throw new InvalidOperationException("The database failed on commit.") : result;

    public override ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default) =>
        Armed
            ? throw new InvalidOperationException("The database failed on commit.")
            : ValueTask.FromResult(result);
}
