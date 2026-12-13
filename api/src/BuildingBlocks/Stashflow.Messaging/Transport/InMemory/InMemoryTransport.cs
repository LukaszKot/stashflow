using System.Collections.Concurrent;

namespace Stashflow.Messaging.Transport.InMemory;

public sealed class InMemoryTransport(TimeProvider timeProvider) : IMessageTransport, IDisposable
{
    private readonly ConcurrentDictionary<string, InMemoryQueue> _queues = new();
    private readonly ConcurrentBag<ITimer> _scheduled = [];

    public Task SendAsync(string queue, MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var inMemoryQueue = Queue(queue);
        var delivery = new InMemoryDelivery(envelope, 1);
        var delay = envelope.PublishAt - timeProvider.GetUtcNow();
        if (delay > TimeSpan.Zero)
        {
            _scheduled.Add(timeProvider.CreateTimer(
                _ => inMemoryQueue.Enqueue(delivery),
                null,
                delay,
                Timeout.InfiniteTimeSpan));
        }
        else
        {
            inMemoryQueue.Enqueue(delivery);
        }

        return Task.CompletedTask;
    }

    public async Task ProcessAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        var inMemoryQueue = Queue(queue);
        while (true)
        {
            var delivery = await inMemoryQueue.DequeueAsync(cancellationToken);
            await handler(new InMemoryIncomingMessage(inMemoryQueue, delivery), cancellationToken);
        }
    }

    public async Task DrainAsync(
        string queue,
        Func<IncomingMessage, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        var inMemoryQueue = Queue(queue);
        while (inMemoryQueue.TryDequeue(out var delivery))
        {
            await handler(new InMemoryIncomingMessage(inMemoryQueue, delivery), cancellationToken);
        }
    }

    public IReadOnlyList<MessageEnvelope> Messages(string queue) => Queue(queue).Messages;

    public IReadOnlyList<MessageEnvelope> DeadLetters(string queue) => Queue(queue).DeadLetters;

    public void Dispose()
    {
        foreach (var timer in _scheduled)
        {
            timer.Dispose();
        }

        foreach (var queue in _queues.Values)
        {
            queue.Dispose();
        }
    }

    private InMemoryQueue Queue(string queue) => _queues.GetOrAdd(queue, _ => new InMemoryQueue());

    private sealed record InMemoryDelivery(MessageEnvelope Envelope, int DeliveryCount);

    private sealed class InMemoryQueue : IDisposable
    {
        private readonly ConcurrentQueue<InMemoryDelivery> _deliveries = new();
        private readonly ConcurrentQueue<MessageEnvelope> _deadLetters = new();
        private readonly SemaphoreSlim _available = new(0);

        public IReadOnlyList<MessageEnvelope> Messages => _deliveries.Select(delivery => delivery.Envelope).ToList();

        public IReadOnlyList<MessageEnvelope> DeadLetters => _deadLetters.ToList();

        public void Enqueue(InMemoryDelivery delivery)
        {
            _deliveries.Enqueue(delivery);
            _available.Release();
        }

        public void DeadLetter(MessageEnvelope envelope) => _deadLetters.Enqueue(envelope);

        public async Task<InMemoryDelivery> DequeueAsync(CancellationToken cancellationToken)
        {
            await _available.WaitAsync(cancellationToken);
            return _deliveries.TryDequeue(out var delivery)
                ? delivery
                : throw new InvalidOperationException("The queue signalled a message it doesn't have.");
        }

        public bool TryDequeue(out InMemoryDelivery delivery)
        {
            if (_available.Wait(0) && _deliveries.TryDequeue(out var next))
            {
                delivery = next;
                return true;
            }

            delivery = null!;
            return false;
        }

        public void Dispose() => _available.Dispose();
    }

    private sealed class InMemoryIncomingMessage(InMemoryQueue queue, InMemoryDelivery delivery)
        : IncomingMessage(delivery.Envelope, delivery.DeliveryCount)
    {
        public override Task CompleteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public override Task AbandonAsync(CancellationToken cancellationToken)
        {
            queue.Enqueue(delivery with { DeliveryCount = delivery.DeliveryCount + 1 });
            return Task.CompletedTask;
        }

        public override Task DeadLetterAsync(string reason, string description, CancellationToken cancellationToken)
        {
            queue.DeadLetter(delivery.Envelope);
            return Task.CompletedTask;
        }
    }
}
