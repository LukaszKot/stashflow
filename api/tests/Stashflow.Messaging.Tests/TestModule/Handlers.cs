using Microsoft.EntityFrameworkCore;

using Stashflow.Messaging.Outbox;

namespace Stashflow.Messaging.Tests.TestModule;

public sealed class WidgetCreatedHandler(TestModuleDbContext context, Outbox<TestModuleDbContext> outbox)
    : IIntegrationMessageHandler<WidgetCreated>
{
    public Task HandleAsync(WidgetCreated message, MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        context.Widgets.Add(new Widget(message.WidgetId, message.Name));
        outbox.Add(new WidgetAcknowledged(message.WidgetId), MessageContext.CausedBy(envelope));
        return Task.CompletedTask;
    }
}

public sealed class StepCompletedHandler(TestModuleDbContext context) : IIntegrationMessageHandler<StepCompleted>
{
    public async Task HandleAsync(StepCompleted message, MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var widget = await context.Widgets.SingleAsync(w => w.Id == message.WidgetId, cancellationToken);
        widget.CompleteStep();
    }
}

public sealed class FlowFinishedHandler(TestModuleDbContext context) : IIntegrationMessageHandler<FlowFinished>
{
    public async Task HandleAsync(FlowFinished message, MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var widget = await context.Widgets.SingleAsync(w => w.Id == message.WidgetId, cancellationToken);
        widget.Finish();
    }
}

public sealed class FailingHandler : IIntegrationMessageHandler<WidgetCreated>
{
    public Task HandleAsync(WidgetCreated message, MessageEnvelope envelope, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The handler always fails.");
}
