namespace KafkaHttpGateway.Domain.Orders;

public class OrderResponse
{
    public long OrderId { get; set; }

    public OrderStateDto OrderState { get; set; }

    public DateTimeOffset OrderCreatedAt { get; set; }

    public string OrderCreatedBy { get; set; } = string.Empty;
}