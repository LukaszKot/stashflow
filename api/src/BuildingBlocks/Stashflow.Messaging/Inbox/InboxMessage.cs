namespace Stashflow.Messaging.Inbox;

public sealed class InboxMessage(Guid messageId, string type, DateTimeOffset processedAt)
{
    public Guid MessageId { get; private set; } = messageId;

    public string Type { get; private set; } = type;

    public DateTimeOffset ProcessedAt { get; private set; } = processedAt;
}
