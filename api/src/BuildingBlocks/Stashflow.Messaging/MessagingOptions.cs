namespace Stashflow.Messaging;

public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    public MessagingTransport Transport { get; set; } = MessagingTransport.ServiceBus;

    public TimeSpan SweepInterval { get; set; } = TimeSpan.FromSeconds(30);

    public int MaxDeliveryCount { get; set; } = 10;

    public ServiceBusOptions ServiceBus { get; set; } = new();
}

public enum MessagingTransport
{
    ServiceBus,
    InMemory,
}

public sealed class ServiceBusOptions
{
    public string? FullyQualifiedNamespace { get; set; }

    public string? ConnectionString { get; set; }
}
