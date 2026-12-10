namespace Stashflow.Messaging.Transport.InMemory;

public sealed class InMemoryTransport : IMessageTransport
{
    public Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task DrainAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public IReadOnlyList<MessageEnvelope> Messages(string queue) => throw new NotImplementedException();

    public IReadOnlyList<MessageEnvelope> DeadLetters(string queue) => throw new NotImplementedException();
}
