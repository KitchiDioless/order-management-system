namespace ProductService.Domain.Entities.Models;

public sealed class OrderCompletedPayload : OrderHistoryPayload
{
    public DateTimeOffset CompletedAt { get; init; }

    public OrderCompletedPayload(DateTimeOffset completedAt)
    {
        CompletedAt = completedAt;
    }
}