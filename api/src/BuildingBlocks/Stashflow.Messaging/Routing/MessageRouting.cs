using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging.Routing;

public sealed class MessageRouting
{
    private readonly Dictionary<string, string[]> _routes = [];

    public MessageRouting Route<TMessage>(params string[] queues)
        where TMessage : IIntegrationMessage
    {
        _routes[TMessage.MessageType] = queues;
        return this;
    }

    public IReadOnlyList<string> QueuesFor(string messageType) =>
        _routes.TryGetValue(messageType, out var queues)
            ? queues
            : throw new InvalidOperationException($"No queue is routed for message type {messageType}.");
}
