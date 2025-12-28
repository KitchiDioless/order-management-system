namespace ProductService.Domain.Entities.Models;

public record PaginatedResult<T>(IEnumerable<T> Items, long TotalCount);