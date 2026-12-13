using Microsoft.EntityFrameworkCore;

using Stashflow.Messaging.Routing;
using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging.Outbox;

public sealed class Outbox<TContext>(TContext context, MessageRouting routing, TimeProvider timeProvider)
    where TContext : DbContext
{
    public MessageEnvelope Add<TMessage>(
        TMessage message,
        MessageContext messageContext,
        DateTimeOffset? publishAt = null)
        where TMessage : IIntegrationMessage
    {
        var envelope = MessageEnvelope.For(message, messageContext, timeProvider.GetUtcNow(), publishAt);
        context.Set<OutboxMessage>().Add(new OutboxMessage(envelope, routing.QueuesFor(TMessage.MessageType)));
        return envelope;
    }
}
