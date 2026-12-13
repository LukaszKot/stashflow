namespace Stashflow.Messaging.Outbox;

public sealed class OutboxDestination
{
    private OutboxDestination() => Queue = null!;

    internal OutboxDestination(string queue) => Queue = queue;

    public string Queue { get; private set; }

    public DateTimeOffset? DispatchedAt { get; private set; }

    public int Attempts { get; private set; }

    internal void RecordAttempt() => Attempts++;

    internal void MarkDispatched(DateTimeOffset dispatchedAt) => DispatchedAt = dispatchedAt;
}
