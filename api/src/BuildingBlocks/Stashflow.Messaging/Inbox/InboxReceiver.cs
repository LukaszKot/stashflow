using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Inbox;

public sealed partial class InboxReceiver<TContext>(
    IServiceScopeFactory scopeFactory,
    ReceiverHandlers<TContext> handlers,
    IOptions<MessagingOptions> options,
    TimeProvider timeProvider,
    ILogger<InboxReceiver<TContext>> logger)
    where TContext : DbContext
{
    public Task HandleAsync(IncomingMessage message, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
