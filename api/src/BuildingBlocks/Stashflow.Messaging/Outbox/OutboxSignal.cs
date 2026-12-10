using Microsoft.EntityFrameworkCore;

namespace Stashflow.Messaging.Outbox;

public sealed class OutboxSignal<TContext> : IDisposable
    where TContext : DbContext
{
    private readonly SemaphoreSlim _semaphore = new(0, 1);

    public void Notify() => throw new NotImplementedException();

    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Dispose() => _semaphore.Dispose();
}
