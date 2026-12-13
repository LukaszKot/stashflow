using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Tests.Infrastructure;

internal sealed class FlakyTransport(IMessageTransport inner, int failures) : IMessageTransport
{
    private int _remainingFailures = failures;

    public Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        Interlocked.Decrement(ref _remainingFailures) >= 0
            ? throw new InvalidOperationException("The broker is unreachable.")
            : inner.SendAsync(queue, envelope, cancellationToken);

    public Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken) =>
        inner.ProcessAsync(queue, handler, cancellationToken);
}
