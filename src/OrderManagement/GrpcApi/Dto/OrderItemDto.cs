namespace GrpcApi.Dto;

public record OrderItemDto(
    long OrderItemId,
    long OrderId,
    long ProductId,
    int OrderItemQuantity);