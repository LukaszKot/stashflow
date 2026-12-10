using System.Diagnostics.Metrics;

namespace Stashflow.Messaging;

public static class MessagingMetrics
{
    public const string MeterName = "Stashflow.Messaging";

    public const string DeadLetteredCounterName = "stashflow.messaging.dead_lettered";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> DeadLetteredCounter = Meter.CreateCounter<long>(DeadLetteredCounterName);

    internal static void DeadLettered(string queue) =>
        DeadLetteredCounter.Add(1, new KeyValuePair<string, object?>("queue", queue));
}
