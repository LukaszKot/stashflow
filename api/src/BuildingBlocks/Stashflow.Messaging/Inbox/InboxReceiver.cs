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
    public async Task HandleAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await ApplyOnceAsync(message.Envelope, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (message.DeliveryCount >= options.Value.MaxDeliveryCount)
            {
                LogDeadLettered(exception, message.Envelope.MessageId, handlers.Queue, message.DeliveryCount);
                await message.DeadLetterAsync("MaxDeliveryCountExceeded", exception.Message, cancellationToken);
                MessagingMetrics.DeadLettered(handlers.Queue);
                return;
            }

            LogHandlingFailed(exception, message.Envelope.MessageId, handlers.Queue, message.DeliveryCount);
            await message.AbandonAsync(cancellationToken);
            return;
        }

        await message.CompleteAsync(cancellationToken);
    }

    private async Task ApplyOnceAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        if (await context.Set<InboxMessage>().AnyAsync(m => m.MessageId == envelope.MessageId, cancellationToken))
        {
            return;
        }

        await handlers.DispatchAsync(scope.ServiceProvider, envelope, cancellationToken);
        context.Set<InboxMessage>().Add(new InboxMessage(envelope.MessageId, envelope.Type, timeProvider.GetUtcNow()));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handling message {MessageId} from {Queue} failed on delivery {DeliveryCount}.")]
    private partial void LogHandlingFailed(Exception exception, Guid messageId, string queue, int deliveryCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} from {Queue} was dead-lettered after {DeliveryCount} deliveries.")]
    private partial void LogDeadLettered(Exception exception, Guid messageId, string queue, int deliveryCount);
}
