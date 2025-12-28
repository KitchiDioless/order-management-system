namespace ProductService.Domain.Entities.Models;

public sealed class OrderItemRemovedPayload : OrderHistoryPayload
{
    public long ProductId { get; init; }

    public OrderItemRemovedPayload(long productId)
    {
        ProductId = productId;
    }
}