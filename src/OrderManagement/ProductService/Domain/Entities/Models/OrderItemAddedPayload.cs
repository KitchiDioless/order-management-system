namespace ProductService.Domain.Entities.Models;

public sealed class OrderItemAddedPayload : OrderHistoryPayload
{
    public long ProductId { get; init; }

    public int Quantity { get; init; }

    public OrderItemAddedPayload(long productId, int quantity)
    {
        ProductId = productId;
        Quantity = quantity;
    }
}