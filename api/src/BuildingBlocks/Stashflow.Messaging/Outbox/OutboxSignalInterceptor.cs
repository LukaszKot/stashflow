using System.Data.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Stashflow.Messaging.Outbox;

internal sealed class OutboxSignalInterceptor<TContext>(OutboxSignal<TContext> signal)
    : DbTransactionInterceptor, ISaveChangesInterceptor
    where TContext : DbContext
{
    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        throw new NotImplementedException();
}
