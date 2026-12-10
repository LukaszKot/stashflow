using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Logging;

namespace Stashflow.Messaging.Transport.ServiceBus;

public sealed partial class ServiceBusTransport(ServiceBusClient client, ILogger<ServiceBusTransport> logger)
    : IMessageTransport, IAsyncDisposable
{
    public Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
