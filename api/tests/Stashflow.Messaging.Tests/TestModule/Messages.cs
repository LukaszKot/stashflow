using Stashflow.SharedKernel.Messaging;

namespace Stashflow.Messaging.Tests.TestModule;

public sealed record WidgetCreated(Guid WidgetId, string Name) : IIntegrationMessage
{
    public static string MessageType => "TestModule.WidgetCreated";

    public static int SchemaVersion => 1;
}

public sealed record WidgetAcknowledged(Guid WidgetId) : IIntegrationMessage
{
    public static string MessageType => "TestModule.WidgetAcknowledged";

    public static int SchemaVersion => 1;
}

public sealed record StepCompleted(Guid WidgetId) : IIntegrationMessage
{
    public static string MessageType => "TestModule.StepCompleted";

    public static int SchemaVersion => 1;
}

public sealed record FlowFinished(Guid WidgetId) : IIntegrationMessage
{
    public static string MessageType => "TestModule.FlowFinished";

    public static int SchemaVersion => 1;
}
