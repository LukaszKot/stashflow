using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Inbox;

public sealed class ReceiverHostedService<TContext>(
    IMessageTransport transport,
    ReceiverHandlers<TContext> handlers,
    InboxReceiver<TContext> receiver) : BackgroundService
    where TContext : DbContext
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        transport.ProcessAsync(handlers.Queue, receiver.HandleAsync, stoppingToken);
}
