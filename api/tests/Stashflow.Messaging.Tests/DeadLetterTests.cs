using System.Diagnostics.Metrics;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.DependencyInjection;

using Stashflow.Messaging.Inbox;
using Stashflow.Messaging.Tests.Infrastructure;
using Stashflow.Messaging.Tests.TestModule;
using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Tests;

public sealed class DeadLetterTests(SqlServerFixture sql, ServiceBusFixture serviceBus)
{
    private const string Queue = ServiceBusFixture.DeadLetterQueue;

    [Fact]
    public async Task T_MSG_04_a_message_whose_handler_always_fails_is_dead_lettered_after_10_deliveries()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        long deadLettered = 0;
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument is { Meter.Name: MessagingMetrics.MeterName, Name: MessagingMetrics.DeadLetteredCounterName })
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((_, measurement, tags, _) =>
        {
            foreach (var tag in tags)
            {
                if (tag is { Key: "queue", Value: Queue })
                {
                    Interlocked.Add(ref deadLettered, measurement);
                }
            }
        });
        listener.Start();

        await using var services = await new TestModuleServices()
            .WithServiceBus(serviceBus.ConnectionString)
            .With(s => s.AddReceiver<TestModuleDbContext>(Queue, handlers => handlers
                .Handle<WidgetCreated, FailingHandler>()))
            .BuildAsync(sql.NewDatabase(), cancellationToken);
        var envelope = MessageEnvelope.For(
            new WidgetCreated(Guid.CreateVersion7(), "poison"),
            TestModuleServices.NewMessageContext(),
            DateTimeOffset.UtcNow);
        await services.GetRequiredService<IMessageTransport>().SendAsync(Queue, envelope, cancellationToken);
        var receiverHost = TestModuleServices.HostedService<ReceiverHostedService<TestModuleDbContext>>(services);

        await receiverHost.StartAsync(cancellationToken);
        await using var client = new ServiceBusClient(serviceBus.ConnectionString);
        await using var deadLetterReceiver = client.CreateReceiver(
            Queue,
            new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
        var deadLetter = await deadLetterReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(60), cancellationToken);
        await receiverHost.StopAsync(cancellationToken);

        Assert.NotNull(deadLetter);
        Assert.Equal(envelope.MessageId.ToString(), deadLetter.MessageId);
        Assert.Equal(10, deadLetter.DeliveryCount);
        Assert.True(Interlocked.Read(ref deadLettered) > 0);
    }
}
