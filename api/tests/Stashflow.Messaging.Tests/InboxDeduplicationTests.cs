using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport.InMemory;

namespace Stashflow.Messaging.Tests;

public sealed class InboxDeduplicationTests(SqlServerFixture sql)
{
    private const string Queue = "sbq-test";

    [Fact]
    public async Task T_MSG_02_a_redelivered_message_is_acknowledged_without_being_applied_again()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetAcknowledged>("sbq-acks"))
            .With(s => s.AddReceiver<TestModuleDbContext>(Queue, handlers => handlers
                .Handle<WidgetCreated, WidgetCreatedHandler>()))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var transport = services.GetRequiredService<InMemoryTransport>();
        var receiver = services.GetRequiredService<InboxReceiver<TestModuleDbContext>>();
        var envelope = MessageEnvelope.For(
            new WidgetCreated(Guid.CreateVersion7(), "dedup"),
            TestModuleServices.NewMessageContext(),
            DateTimeOffset.UtcNow);

        await transport.SendAsync(Queue, envelope, cancellationToken);
        await transport.SendAsync(Queue, envelope, cancellationToken);
        await transport.DrainAsync(Queue, receiver.HandleAsync, cancellationToken);

        Assert.Empty(transport.Messages(Queue));
        Assert.Empty(transport.DeadLetters(Queue));
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TestModuleDbContext>();
        Assert.Single(await context.Widgets.ToListAsync(cancellationToken));
        Assert.Single(await context.Set<OutboxMessage>()
            .Where(message => message.Type == WidgetAcknowledged.MessageType)
            .ToListAsync(cancellationToken));
    }
}
