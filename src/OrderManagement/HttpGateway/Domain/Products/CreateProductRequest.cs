namespace HttpGateway.Domain.Products;

public class CreateProductRequest
{
    public string ProductName { get; set; } = string.Empty;

    public decimal Price { get; set; }
}