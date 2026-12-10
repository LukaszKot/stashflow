using Microsoft.EntityFrameworkCore;

using Stashflow.Messaging.Routing;
using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging.Outbox;

public sealed class Outbox<TContext>(TContext context, MessageRouting routing, TimeProvider timeProvider)
    where TContext : DbContext
{
    public MessageEnvelope Add<TMessage>(TMessage message, MessageContext messageContext)
        where TMessage : IIntegrationMessage =>
        throw new NotImplementedException();
}
