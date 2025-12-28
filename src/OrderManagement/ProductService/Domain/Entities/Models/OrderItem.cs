namespace ProductService.Domain.Entities.Models;

public class OrderItem(
    long orderItemId,
    long orderId,
    long productId,
    int orderItemQuantity,
    bool orderItemDeleted = false)
{
    public long OrderItemId { get; set; } = orderItemId;

    public long OrderId { get; set; } = orderId;

    public long ProductId { get; set; } = productId;

    public int OrderItemQuantity { get; set; } = orderItemQuantity;

    public bool OrderItemDeleted { get; set; } = orderItemDeleted;
}