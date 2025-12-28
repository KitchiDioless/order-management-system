using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Repositories;

public interface IProductRepository
{
    Task<Product> CreateAsync(Product product, CancellationToken cancellationToken);

    Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken);

    Task<PaginatedResult<Product>> FindAsync(
        IEnumerable<long>? ids,
        decimal? minPrice,
        decimal? maxPrice,
        string? nameSubstring,
        int limit,
        int offset,
        CancellationToken cancellationToken);
}