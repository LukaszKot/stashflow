using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Outbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;

namespace Stashflow.Messaging.Tests;

public sealed class OutboxAtomicityTests(SqlServerFixture sql)
{
    [Fact]
    public async Task T_MSG_01_a_failed_commit_persists_neither_the_change_nor_the_outbox_message()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var failingCommit = new FailingCommitInterceptor();
        await using var services = await new TestModuleServices()
            .WithRoutes(routes => routes.Route<WidgetCreated>("sbq-test"))
            .WithInterceptor(failingCommit)
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        failingCommit.Armed = true;

        await using (var scope = services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<TestModuleDbContext>();
            var outbox = scope.ServiceProvider.GetRequiredService<Outbox<TestModuleDbContext>>();
            var widgetId = Guid.CreateVersion7();

            context.Widgets.Add(new Widget(widgetId, "atomic"));
            outbox.Add(new WidgetCreated(widgetId, "atomic"), TestModuleServices.NewMessageContext());

            await Assert.ThrowsAnyAsync<Exception>(() => context.SaveChangesAsync(cancellationToken));
        }

        failingCommit.Armed = false;
        await using var verification = services.CreateAsyncScope();
        var verificationContext = verification.ServiceProvider.GetRequiredService<TestModuleDbContext>();
        Assert.Empty(await verificationContext.Widgets.ToListAsync(cancellationToken));
        Assert.Empty(await verificationContext.Set<OutboxMessage>().ToListAsync(cancellationToken));
    }
}
