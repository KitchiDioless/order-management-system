namespace KafkaHttpGateway.Domain.Orders;

public enum OrderStateDto
{
    Created,
    Processing,
    Completed,
    Canceled,
}