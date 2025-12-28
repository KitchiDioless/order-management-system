namespace ProductService.Domain.Entities.Models;

public enum OrderHistoryType
{
    Created,
    ItemAdded,
    ItemRemoved,
    Processing,
    Completed,
    Cancelled,
}