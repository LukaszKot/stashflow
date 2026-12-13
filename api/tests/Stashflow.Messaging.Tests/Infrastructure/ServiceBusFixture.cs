using Testcontainers.ServiceBus;

[assembly: AssemblyFixture(typeof(Stashflow.Messaging.Tests.Infrastructure.ServiceBusFixture))]

namespace Stashflow.Messaging.Tests.Infrastructure;

public sealed class ServiceBusFixture : IAsyncLifetime
{
    public const string EndToEndQueue = "sbq-e2e";
    public const string EndToEndAcknowledgementQueue = "sbq-e2e-acks";
    public const string DeadLetterQueue = "sbq-deadletter";
    public const string ScheduledQueue = "sbq-scheduled";

    private readonly ServiceBusContainer _container =
        new ServiceBusBuilder("mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1")
            .WithAcceptLicenseAgreement(true)
            .WithConfig(Path.Combine(AppContext.BaseDirectory, "servicebus-config.json"))
            .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
