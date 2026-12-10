using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Stashflow.Messaging.Outbox;

public sealed partial class OutboxDispatcherService<TContext>(
    OutboxDispatcher<TContext> dispatcher,
    OutboxSignal<TContext> signal,
    IOptions<MessagingOptions> options,
    ILogger<OutboxDispatcherService<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        throw new NotImplementedException();
}
