using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport.InMemory;

namespace Stashflow.Messaging.Tests;

public sealed class DispatcherFanOutTests(SqlServerFixture sql)
{
    [Fact]
    public async Task T_MSG_05_a_message_routed_to_two_queues_is_sent_to_both_and_both_are_marked_dispatched()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetCreated>("sbq-ledger", "sbq-forecasting"))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        MessageEnvelope envelope;
        await using (var scope = services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<TestModuleDbContext>();
            envelope = scope.ServiceProvider.GetRequiredService<Outbox<TestModuleDbContext>>()
                .Add(new WidgetCreated(Guid.CreateVersion7(), "fan-out"), TestModuleServices.NewMessageContext());
            await context.SaveChangesAsync(cancellationToken);
        }

        await services.GetRequiredService<OutboxDispatcher<TestModuleDbContext>>().DispatchPendingAsync(cancellationToken);

        Assert.Contains(transport.Messages("sbq-ledger"), message => message.MessageId == envelope.MessageId);
        Assert.Contains(transport.Messages("sbq-forecasting"), message => message.MessageId == envelope.MessageId);
        await using var verification = services.CreateAsyncScope();
        var outboxMessage = await verification.ServiceProvider.GetRequiredService<TestModuleDbContext>()
            .Set<OutboxMessage>()
            .SingleAsync(message => message.MessageId == envelope.MessageId, cancellationToken);
        Assert.Equal(["sbq-forecasting", "sbq-ledger"], outboxMessage.Destinations.Select(d => d.Queue).Order());
        Assert.All(outboxMessage.Destinations, destination => Assert.NotNull(destination.DispatchedAt));
    }
}
