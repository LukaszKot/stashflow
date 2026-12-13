namespace Stashflow.Messaging.Transport;

public abstract class IncomingMessage(MessageEnvelope envelope, int deliveryCount)
{
    public MessageEnvelope Envelope { get; } = envelope;

    public int DeliveryCount { get; } = deliveryCount;

    public abstract Task CompleteAsync(CancellationToken cancellationToken);

    public abstract Task AbandonAsync(CancellationToken cancellationToken);

    public abstract Task DeadLetterAsync(string reason, string description, CancellationToken cancellationToken);
}
