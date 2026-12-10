using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Outbox;

public sealed partial class OutboxDispatcher<TContext>(
    IServiceScopeFactory scopeFactory,
    IMessageTransport transport,
    TimeProvider timeProvider,
    ILogger<OutboxDispatcher<TContext>> logger) : IDisposable
    where TContext : DbContext
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task DispatchPendingAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public void Dispose() => _gate.Dispose();
}
