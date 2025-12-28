namespace HttpGateway.Domain.Orders;

public class AddItemToOrderRequest
{
    public long ProductId { get; set; }

    public int Quantity { get; set; }
}