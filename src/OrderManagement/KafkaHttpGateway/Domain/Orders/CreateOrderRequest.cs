namespace KafkaHttpGateway.Domain.Orders;

public class CreateOrderRequest
{
    public OrderStateDto OrderState { get; set; } = OrderStateDto.Created;

    public DateTimeOffset OrderCreatedAt { get; set; }

    public string OrderCreatedBy { get; set; } = string.Empty;
}