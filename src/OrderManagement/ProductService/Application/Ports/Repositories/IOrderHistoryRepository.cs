using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Repositories;

public interface IOrderHistoryRepository
{
    Task AddAsync(
        long orderId,
        OrderHistoryType historyType,
        OrderHistoryPayload payload,
        CancellationToken cancellationToken);

    Task<PaginatedResult<OrderHistoryLog>> FindAsync(
        long orderId,
        OrderHistoryType? historyType,
        int limit,
        int offset,
        CancellationToken cancellationToken);
}