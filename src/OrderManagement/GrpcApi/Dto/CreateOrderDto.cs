namespace GrpcApi.Dto;

public record CreateOrderDto(
    int OrderId,
    OrderState OrderState,
    DateTimeOffset OrderCreatedAt,
    string OrderCreatedBy);