using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Repositories;

public interface IOrderRepository
{
    Task<Order> CreateAsync(Order order, CancellationToken cancellationToken);

    Task UpdateStatusAsync(long orderId, OrderState newStatus, CancellationToken cancellationToken);

    Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken);
}