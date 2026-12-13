using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging.Inbox;

public sealed class ReceiverHandlers<TContext>(string queue)
    where TContext : DbContext
{
    private readonly Dictionary<string, Func<IServiceProvider, MessageEnvelope, CancellationToken, Task>> _handlers = [];
    private readonly List<Type> _handlerTypes = [];

    public string Queue { get; } = queue;

    internal IReadOnlyList<Type> HandlerTypes => _handlerTypes;

    public ReceiverHandlers<TContext> Handle<TMessage, THandler>()
        where TMessage : IIntegrationMessage
        where THandler : class, IIntegrationMessageHandler<TMessage>
    {
        _handlerTypes.Add(typeof(THandler));
        _handlers[TMessage.MessageType] = static (services, envelope, cancellationToken) =>
            services.GetRequiredService<THandler>().HandleAsync(envelope.Deserialize<TMessage>(), envelope, cancellationToken);
        return this;
    }

    internal Task DispatchAsync(IServiceProvider services, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        _handlers.TryGetValue(envelope.Type, out var handle)
            ? handle(services, envelope, cancellationToken)
            : throw new InvalidOperationException($"{Queue} has no handler for message type {envelope.Type}.");
}
