using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport;
using Stashflow.Messaging.Transport.InMemory;

namespace Stashflow.Messaging.Tests;

public sealed class DispatcherTriggerTests(SqlServerFixture sql)
{
    private const string Queue = "sbq-test";

    [Fact]
    public async Task A_committed_outbox_message_is_dispatched_on_the_fast_path_without_waiting_for_the_sweep()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetCreated>(Queue))
            .WithSetting("Messaging:SweepInterval", "01:00:00")
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        var dispatcherService = await StartDispatcherAsync(services, cancellationToken);

        var envelope = await AddToOutboxAsync(services, cancellationToken);

        await Eventually.HoldsAsync(
            () => transport.Messages(Queue).Any(message => message.MessageId == envelope.MessageId),
            TimeSpan.FromSeconds(10),
            cancellationToken);
        await dispatcherService.StopAsync(cancellationToken);
    }

    [Fact]
    public async Task T_MSG_06_the_sweep_dispatches_a_message_whose_fast_path_send_failed()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetCreated>(Queue))
            .WithSetting("Messaging:SweepInterval", "00:00:00.200")
            .With(s => s.AddSingleton<IMessageTransport>(provider =>
                new FlakyTransport(provider.GetRequiredService<InMemoryTransport>(), failures: 1)))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        var dispatcherService = await StartDispatcherAsync(services, cancellationToken);

        var envelope = await AddToOutboxAsync(services, cancellationToken);

        await Eventually.HoldsAsync(
            () => transport.Messages(Queue).Any(message => message.MessageId == envelope.MessageId),
            TimeSpan.FromSeconds(10),
            cancellationToken);
        await dispatcherService.StopAsync(cancellationToken);
        await using var verification = services.CreateAsyncScope();
        var destination = (await verification.ServiceProvider.GetRequiredService<TestModuleDbContext>()
                .Set<OutboxMessage>()
                .SingleAsync(message => message.MessageId == envelope.MessageId, cancellationToken))
            .Destinations.Single();
        Assert.Equal(2, destination.Attempts);
        Assert.NotNull(destination.DispatchedAt);
    }

    private static async Task<OutboxDispatcherService<TestModuleDbContext>> StartDispatcherAsync(
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var dispatcherService = TestModuleServices.HostedService<OutboxDispatcherService<TestModuleDbContext>>(services);
        await dispatcherService.StartAsync(cancellationToken);
        await services.GetRequiredService<OutboxDispatcher<TestModuleDbContext>>().DispatchPendingAsync(cancellationToken);
        return dispatcherService;
    }

    private static async Task<MessageEnvelope> AddToOutboxAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var envelope = scope.ServiceProvider.GetRequiredService<Outbox<TestModuleDbContext>>()
            .Add(new WidgetCreated(Guid.CreateVersion7(), "trigger"), TestModuleServices.NewMessageContext());
        await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>().SaveChangesAsync(cancellationToken);
        return envelope;
    }
}
