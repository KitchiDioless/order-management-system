namespace Kafka.Interfaces;

public interface IMessageHandler<TKey, TValue>
{
    Task HandleAsync(
        IReadOnlyCollection<Message<TKey, TValue>> messages,
        CancellationToken cancellationToken = default);
}

public record Message<TKey, TValue>(TKey Key, TValue Value, DateTimeOffset Timestamp);