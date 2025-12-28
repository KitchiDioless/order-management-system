using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Repositories;

public interface IOrderItemRepository
{
    Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken);

    Task<OrderItem> UpdateQuantityAsync(
        long orderItemId,
        long newOrderItemQuantity,
        CancellationToken cancellationToken);

    Task<OrderItem?> FindOrderItemByIdAsync(long orderItemId, CancellationToken cancellationToken);

    Task SoftDeleteAsync(long orderItemId, CancellationToken cancellationToken);
}