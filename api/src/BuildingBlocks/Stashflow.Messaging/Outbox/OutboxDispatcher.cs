using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Stashflow.Messaging.Transport;

namespace Stashflow.Messaging.Outbox;

public sealed partial class OutboxDispatcher<TContext>(
    IServiceScopeFactory scopeFactory,
    IMessageTransport transport,
    TimeProvider timeProvider,
    ILogger<OutboxDispatcher<TContext>> logger) : IDisposable
    where TContext : DbContext
{
    private const int BatchSize = 100;

    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            var pending = await context.Set<OutboxMessage>()
                .Where(message => message.Destinations.Any(destination => destination.DispatchedAt == null))
                .OrderBy(message => message.OccurredAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var message in pending)
            {
                foreach (var destination in message.Destinations.Where(destination => destination.DispatchedAt is null))
                {
                    await SendAsync(message, destination, cancellationToken);
                }

                await context.SaveChangesAsync(cancellationToken);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task SendAsync(OutboxMessage message, OutboxDestination destination, CancellationToken cancellationToken)
    {
        destination.RecordAttempt();
        try
        {
            await transport.SendAsync(destination.Queue, message.ToEnvelope(), cancellationToken);
            destination.MarkDispatched(timeProvider.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSendFailed(exception, message.MessageId, destination.Queue, destination.Attempts);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending message {MessageId} to {Queue} failed on attempt {Attempt}.")]
    private partial void LogSendFailed(Exception exception, Guid messageId, string queue, int attempt);
}
