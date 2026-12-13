using System.Text.Json;

using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging;

public sealed record MessageEnvelope(
    Guid MessageId,
    string Type,
    int SchemaVersion,
    Guid CorrelationId,
    Guid? CausationId,
    Guid OwnerUserId,
    DateTimeOffset OccurredAt,
    DateTimeOffset PublishAt,
    string Payload)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static MessageEnvelope For<TMessage>(
        TMessage message,
        MessageContext context,
        DateTimeOffset occurredAt,
        DateTimeOffset? publishAt = null)
        where TMessage : IIntegrationMessage =>
        new(
            Guid.CreateVersion7(occurredAt),
            TMessage.MessageType,
            TMessage.SchemaVersion,
            context.CorrelationId,
            context.CausationId,
            context.OwnerUserId,
            occurredAt,
            publishAt ?? occurredAt,
            JsonSerializer.Serialize(message, SerializerOptions));

    public TMessage Deserialize<TMessage>()
        where TMessage : IIntegrationMessage =>
        JsonSerializer.Deserialize<TMessage>(Payload, SerializerOptions)
            ?? throw new InvalidOperationException($"Message {MessageId} has an empty payload.");
}
