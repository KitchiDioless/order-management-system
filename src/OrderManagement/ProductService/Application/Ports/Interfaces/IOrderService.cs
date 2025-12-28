using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Interfaces;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(CreateOrderDto createOrderDto, CancellationToken cancellationToken);

    Task<OrderItem> AddItemToOrderAsync(OrderItemDto orderItemDto, CancellationToken cancellationToken);

    Task RemoveItemFromOrderAsync(long orderItemId, CancellationToken cancellationToken);

    Task SubmitOrderForProcessingAsync(long orderId, CancellationToken cancellationToken);

    Task CompleteOrderAsync(long orderId, CancellationToken cancellationToken);

    Task CancelOrderAsync(long orderId, CancellationToken cancellationToken);

    Task<PaginatedResult<OrderHistoryLog>> GetOrderHistoryAsync(
        long orderId,
        OrderHistoryType? orderItemKind,
        int limit,
        int offset,
        CancellationToken cancellationToken = default);
}