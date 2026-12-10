namespace Stashflow.Messaging;

public sealed record MessageContext(Guid OwnerUserId, Guid CorrelationId, Guid? CausationId = null)
{
    public static MessageContext CausedBy(MessageEnvelope envelope) =>
        new(envelope.OwnerUserId, envelope.CorrelationId, envelope.MessageId);
}
