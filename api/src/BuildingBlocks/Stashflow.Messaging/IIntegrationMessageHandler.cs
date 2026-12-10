using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging;

public interface IIntegrationMessageHandler<in TMessage>
    where TMessage : IIntegrationMessage
{
    Task HandleAsync(TMessage message, MessageEnvelope envelope, CancellationToken cancellationToken);
}
