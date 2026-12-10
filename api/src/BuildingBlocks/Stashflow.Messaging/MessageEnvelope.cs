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
    string Payload)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static MessageEnvelope For<TMessage>(TMessage message, MessageContext context, DateTimeOffset occurredAt)
        where TMessage : IIntegrationMessage =>
        throw new NotImplementedException();

    public TMessage Deserialize<TMessage>()
        where TMessage : IIntegrationMessage =>
        throw new NotImplementedException();
}
