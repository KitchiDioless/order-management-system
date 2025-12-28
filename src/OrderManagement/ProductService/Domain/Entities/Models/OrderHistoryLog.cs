namespace ProductService.Domain.Entities.Models;

public class OrderHistoryLog(DateTimeOffset createdAt, OrderHistoryType kind, string message)
{
    public DateTimeOffset CreatedAt { get; set; } = createdAt;

    public OrderHistoryType Kind { get; set; } = kind;

    public string Message { get; set; } = message;
}