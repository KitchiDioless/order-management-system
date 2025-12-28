using ProductService.Domain.Entities.Models;

namespace ProductService.Domain.Entities.Dto;

public record CreateOrderDto(
    int OrderId,
    OrderState OrderState,
    DateTimeOffset OrderCreatedAt,
    string OrderCreatedBy);