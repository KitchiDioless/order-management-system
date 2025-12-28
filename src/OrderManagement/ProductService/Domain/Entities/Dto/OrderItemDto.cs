namespace ProductService.Domain.Entities.Dto;

public record OrderItemDto(
    long OrderItemId,
    long OrderId,
    long ProductId,
    int OrderItemQuantity);