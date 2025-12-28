namespace ProductService.Domain.Entities.Models;

public sealed class OrderCreatedPayload : OrderHistoryPayload
{
    public string CreatedBy { get; init; } = string.Empty;

    public OrderCreatedPayload(string createdBy)
    {
        CreatedBy = createdBy;
    }
}
