namespace HttpGateway.Domain.Products;

public class ProductResponse
{
    public long ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal Price { get; set; }
}