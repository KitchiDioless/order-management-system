namespace ProductService.Domain.Entities.Models;

public enum OrderState
{
    Created,
    Processing,
    Completed,
    Canceled,
}