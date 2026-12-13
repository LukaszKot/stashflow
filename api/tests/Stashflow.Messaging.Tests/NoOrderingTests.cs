using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport.InMemory;

namespace Stashflow.Messaging.Tests;

public sealed class NoOrderingTests(SqlServerFixture sql)
{
    private const string Queue = "sbq-test";

    [Fact]
    public async Task T_MSG_03_a_late_duplicate_after_the_confirming_message_leaves_the_state_unchanged()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .With(s => s.AddReceiver<TestModuleDbContext>(Queue, handlers => handlers
                .Handle<StepCompleted, StepCompletedHandler>()
                .Handle<FlowFinished, FlowFinishedHandler>()))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        var receiver = services.GetRequiredService<InboxReceiver<TestModuleDbContext>>();
        var widgetId = Guid.CreateVersion7();
        await using (var seed = services.CreateAsyncScope())
        {
            var context = seed.ServiceProvider.GetRequiredService<TestModuleDbContext>();
            context.Widgets.Add(new Widget(widgetId, "unordered"));
            await context.SaveChangesAsync(cancellationToken);
        }

        var messageContext = TestModuleServices.NewMessageContext();
        var stepCompleted = MessageEnvelope.For(new StepCompleted(widgetId), messageContext, DateTimeOffset.UtcNow);
        var flowFinished = MessageEnvelope.For(new FlowFinished(widgetId), messageContext, DateTimeOffset.UtcNow);

        foreach (var envelope in new[] { stepCompleted, flowFinished, stepCompleted })
        {
            await transport.SendAsync(Queue, envelope, cancellationToken);
            await transport.DrainAsync(Queue, receiver.HandleAsync, cancellationToken);
        }

        Assert.Empty(transport.Messages(Queue));
        Assert.Empty(transport.DeadLetters(Queue));
        await using var scope = services.CreateAsyncScope();
        var widget = await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>().Widgets
            .SingleAsync(w => w.Id == widgetId, cancellationToken);
        Assert.Equal(1, widget.Steps);
        Assert.True(widget.Finished);
    }
}
