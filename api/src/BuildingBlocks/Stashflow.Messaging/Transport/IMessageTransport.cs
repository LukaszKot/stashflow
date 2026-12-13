namespace Stashflow.Messaging.Transport;

public interface IMessageTransport
{
    Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken);

    Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken);
}
