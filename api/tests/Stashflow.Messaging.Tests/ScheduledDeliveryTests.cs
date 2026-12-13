using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport;
using Stashflow.Messaging.Transport.InMemory;

namespace Stashflow.Messaging.Tests;

public sealed class ScheduledDeliveryTests(SqlServerFixture sql, ServiceBusFixture serviceBus)
{
    private const string Queue = "sbq-test";

    [Fact]
    public async Task T_MSG_07_a_message_published_in_the_future_is_dispatched_now_but_delivered_when_due()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetCreated>(Queue))
            .With(s => s.AddSingleton<TimeProvider>(time))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        var publishAt = time.GetUtcNow().AddDays(3);
        MessageEnvelope envelope;
        await using (var scope = services.CreateAsyncScope())
        {
            envelope = scope.ServiceProvider.GetRequiredService<Outbox<TestModuleDbContext>>().Add(
                new WidgetCreated(Guid.CreateVersion7(), "reminder"),
                TestModuleServices.NewMessageContext(),
                publishAt);
            await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>().SaveChangesAsync(cancellationToken);
        }

        await services.GetRequiredService<OutboxDispatcher<TestModuleDbContext>>().DispatchPendingAsync(cancellationToken);

        await using (var verification = services.CreateAsyncScope())
        {
            var outboxMessage = await verification.ServiceProvider.GetRequiredService<TestModuleDbContext>()
                .Set<OutboxMessage>()
                .SingleAsync(message => message.MessageId == envelope.MessageId, cancellationToken);
            Assert.Equal(publishAt, outboxMessage.PublishAt);
            Assert.NotNull(outboxMessage.Destinations.Single().DispatchedAt);
        }

        Assert.Empty(transport.Messages(Queue));

        time.Advance(TimeSpan.FromDays(3) - TimeSpan.FromSeconds(1));
        Assert.Empty(transport.Messages(Queue));

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Contains(transport.Messages(Queue), message => message.MessageId == envelope.MessageId);
    }

    [Fact]
    public async Task T_MSG_07_the_broker_holds_a_scheduled_message_until_it_is_due()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithServiceBus(serviceBus.ConnectionString)
            .WithRoutes(routes => routes.Route<WidgetAcknowledged>(ServiceBusFixture.EndToEndAcknowledgementQueue))
            .With(s => s.AddReceiver<TestModuleDbContext>(ServiceBusFixture.ScheduledQueue, handlers => handlers
                .Handle<WidgetCreated, WidgetCreatedHandler>()))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var publishAt = DateTimeOffset.UtcNow.AddSeconds(5);
        var envelope = MessageEnvelope.For(
            new WidgetCreated(Guid.CreateVersion7(), "scheduled"),
            TestModuleServices.NewMessageContext(),
            DateTimeOffset.UtcNow,
            publishAt);
        await services.GetRequiredService<IMessageTransport>()
            .SendAsync(ServiceBusFixture.ScheduledQueue, envelope, cancellationToken);
        var receiverHost = TestModuleServices.HostedService<ReceiverHostedService<TestModuleDbContext>>(services);

        await receiverHost.StartAsync(cancellationToken);
        InboxMessage? processed = null;
        await Eventually.HoldsAsync(
            async () =>
            {
                await using var scope = services.CreateAsyncScope();
                processed = await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>()
                    .Set<InboxMessage>()
                    .SingleOrDefaultAsync(message => message.MessageId == envelope.MessageId, cancellationToken);
                return processed is not null;
            },
            TimeSpan.FromSeconds(30),
            cancellationToken);
        await receiverHost.StopAsync(cancellationToken);

        Assert.True(processed!.ProcessedAt >= publishAt - TimeSpan.FromSeconds(1));
    }
}
