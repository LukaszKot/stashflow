using System.Collections.Concurrent;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging;

namespace Stashflow.Messaging.Transport.ServiceBus;

public sealed partial class ServiceBusTransport(
    ServiceBusClient client,
    TimeProvider timeProvider,
    ILogger<ServiceBusTransport> logger) : IMessageTransport, IAsyncDisposable
{
    private const string SchemaVersionProperty = "SchemaVersion";
    private const string CausationIdProperty = "CausationId";
    private const string OwnerUserIdProperty = "OwnerUserId";
    private const string OccurredAtProperty = "OccurredAt";
    private const string PublishAtProperty = "PublishAt";

    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new();

    public Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        _senders.GetOrAdd(queue, client.CreateSender).SendMessageAsync(ToServiceBusMessage(envelope), cancellationToken);

    private ServiceBusMessage ToServiceBusMessage(MessageEnvelope envelope)
    {
        var message = new ServiceBusMessage(BinaryData.FromString(envelope.Payload))
        {
            MessageId = envelope.MessageId.ToString(),
            Subject = envelope.Type,
            CorrelationId = envelope.CorrelationId.ToString(),
            ContentType = "application/json",
        };
        message.ApplicationProperties[SchemaVersionProperty] = envelope.SchemaVersion;
        message.ApplicationProperties[OwnerUserIdProperty] = envelope.OwnerUserId;
        message.ApplicationProperties[OccurredAtProperty] = envelope.OccurredAt;
        message.ApplicationProperties[PublishAtProperty] = envelope.PublishAt;
        if (envelope.CausationId is { } causationId)
        {
            message.ApplicationProperties[CausationIdProperty] = causationId;
        }

        if (envelope.PublishAt > timeProvider.GetUtcNow())
        {
            message.ScheduledEnqueueTime = envelope.PublishAt;
        }

        return message;
    }

    public async Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        await using var processor = client.CreateProcessor(queue, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            ReceiveMode = ServiceBusReceiveMode.PeekLock,
            MaxConcurrentCalls = 1,
        });
        processor.ProcessMessageAsync += args =>
            handler(new ServiceBusIncomingMessage(args, ToEnvelope(args.Message)), args.CancellationToken);
        processor.ProcessErrorAsync += args =>
        {
            LogProcessorError(args.Exception, queue, args.ErrorSource.ToString());
            return Task.CompletedTask;
        };

        await processor.StartProcessingAsync(cancellationToken);
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        finally
        {
            await processor.StopProcessingAsync(CancellationToken.None);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync();
        }
    }

    private static MessageEnvelope ToEnvelope(ServiceBusReceivedMessage message) =>
        new(
            Guid.Parse(message.MessageId),
            message.Subject,
            (int)message.ApplicationProperties[SchemaVersionProperty],
            Guid.Parse(message.CorrelationId),
            message.ApplicationProperties.TryGetValue(CausationIdProperty, out var causationId) ? (Guid)causationId : null,
            (Guid)message.ApplicationProperties[OwnerUserIdProperty],
            (DateTimeOffset)message.ApplicationProperties[OccurredAtProperty],
            (DateTimeOffset)message.ApplicationProperties[PublishAtProperty],
            message.Body.ToString());

    [LoggerMessage(Level = LogLevel.Error, Message = "The Service Bus processor for {Queue} reported an error from {ErrorSource}.")]
    private partial void LogProcessorError(Exception exception, string queue, string errorSource);

    private sealed class ServiceBusIncomingMessage(ProcessMessageEventArgs args, MessageEnvelope envelope)
        : IncomingMessage(envelope, args.Message.DeliveryCount)
    {
        public override Task CompleteAsync(CancellationToken cancellationToken) =>
            args.CompleteMessageAsync(args.Message, cancellationToken);

        public override Task AbandonAsync(CancellationToken cancellationToken) =>
            args.AbandonMessageAsync(args.Message, cancellationToken: cancellationToken);

        public override Task DeadLetterAsync(string reason, string description, CancellationToken cancellationToken) =>
            args.DeadLetterMessageAsync(args.Message, reason, description, cancellationToken);
    }
}
