namespace ProductService.Domain.Entities.Models;

public class Order(
    long orderId,
    OrderState orderState,
    DateTimeOffset orderCreatedAt,
    string orderCreatedBy,
    IList<OrderItem> orderItems)
{
    public long OrderId { get; set; } = orderId;

    public OrderState OrderState { get; set; } = orderState;

    public DateTimeOffset OrderCreatedAt { get; set; } = orderCreatedAt;

    public string OrderCreatedBy { get; set; } = orderCreatedBy;

    public IList<OrderItem> Items { get; private set; } = orderItems;
}