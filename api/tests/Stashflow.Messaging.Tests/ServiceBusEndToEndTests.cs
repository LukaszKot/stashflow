using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;

namespace Stashflow.Messaging.Tests;

public sealed class ServiceBusEndToEndTests(SqlServerFixture sql, ServiceBusFixture serviceBus)
{
    [Fact]
    public async Task An_outbox_message_travels_through_the_emulator_into_the_receivers_inbox()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithServiceBus(serviceBus.ConnectionString)
            .WithRoutes(routes => routes
                .Route<WidgetCreated>(ServiceBusFixture.EndToEndQueue)
                .Route<WidgetAcknowledged>(ServiceBusFixture.EndToEndAcknowledgementQueue))
            .With(s => s.AddReceiver<TestModuleDbContext>(ServiceBusFixture.EndToEndQueue, handlers => handlers
                .Handle<WidgetCreated, WidgetCreatedHandler>()))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var hostedServices = services.GetServices<IHostedService>().ToList();
        foreach (var hostedService in hostedServices)
        {
            await hostedService.StartAsync(cancellationToken);
        }

        var widgetId = Guid.CreateVersion7();
        MessageEnvelope envelope;
        await using (var scope = services.CreateAsyncScope())
        {
            envelope = scope.ServiceProvider.GetRequiredService<Outbox<TestModuleDbContext>>()
                .Add(new WidgetCreated(widgetId, "end-to-end"), TestModuleServices.NewMessageContext());
            await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>().SaveChangesAsync(cancellationToken);
        }

        await Eventually.HoldsAsync(
            async () =>
            {
                await using var scope = services.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<TestModuleDbContext>()
                    .Set<InboxMessage>()
                    .AnyAsync(message => message.MessageId == envelope.MessageId, cancellationToken);
            },
            TimeSpan.FromSeconds(30),
            cancellationToken);
        foreach (var hostedService in hostedServices)
        {
            await hostedService.StopAsync(cancellationToken);
        }

        await using var verification = services.CreateAsyncScope();
        Assert.True(await verification.ServiceProvider.GetRequiredService<TestModuleDbContext>().Widgets
            .AnyAsync(widget => widget.Id == widgetId, cancellationToken));
    }
}
