namespace ProductService.Domain.Entities.Models;

public class Product(
    long productId,
    string productName,
    decimal money)
{
    public long ProductId { get; set; } = productId;

    public string ProductName { get; set; } = productName;

    public decimal Money { get; set; } = money;
}