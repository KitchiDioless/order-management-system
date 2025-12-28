namespace GrpcApi.Dto;

public record CreateProductDto(
    long ProductId,
    string ProductName,
    decimal Money);