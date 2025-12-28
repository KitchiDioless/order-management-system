namespace ProductService.Domain.Entities.Dto;

public record CreateProductDto(
    long ProductId,
    string ProductName,
    decimal Money);