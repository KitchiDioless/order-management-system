namespace OrderService.Domain.Interfaces;

public interface IOrderCreationProducer
{
    Task PublishOrderCreatedAsync(
        long orderId,
        DateTimeOffset createdAt,
        string createdBy,
        CancellationToken cancellationToken = default);

    Task PublishOrderSubmittedForProcessingAsync(
        long orderId,
        DateTimeOffset submittedAt,
        CancellationToken cancellationToken = default);
}