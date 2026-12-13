namespace Stashflow.Messaging.Outbox;

public sealed class OutboxMessage
{
    private readonly List<OutboxDestination> _destinations = [];

    private OutboxMessage()
    {
        Type = null!;
        Payload = null!;
    }

    internal OutboxMessage(MessageEnvelope envelope, IEnumerable<string> queues)
    {
        MessageId = envelope.MessageId;
        Type = envelope.Type;
        SchemaVersion = envelope.SchemaVersion;
        CorrelationId = envelope.CorrelationId;
        CausationId = envelope.CausationId;
        OwnerUserId = envelope.OwnerUserId;
        OccurredAt = envelope.OccurredAt;
        PublishAt = envelope.PublishAt;
        Payload = envelope.Payload;
        _destinations.AddRange(queues.Select(queue => new OutboxDestination(queue)));
    }

    public Guid MessageId { get; private set; }

    public string Type { get; private set; }

    public int SchemaVersion { get; private set; }

    public Guid CorrelationId { get; private set; }

    public Guid? CausationId { get; private set; }

    public Guid OwnerUserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset PublishAt { get; private set; }

    public string Payload { get; private set; }

    public IReadOnlyCollection<OutboxDestination> Destinations => _destinations;

    internal MessageEnvelope ToEnvelope() =>
        new(MessageId, Type, SchemaVersion, CorrelationId, CausationId, OwnerUserId, OccurredAt, PublishAt, Payload);
}
