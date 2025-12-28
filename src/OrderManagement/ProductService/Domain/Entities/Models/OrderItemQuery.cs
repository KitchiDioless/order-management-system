namespace ProductService.Domain.Entities.Models;

public record OrderItemQuery(
    IEnumerable<long>? OrderIds,
    IEnumerable<long>? ProductIds,
    bool? IsDeleted,
    int Limit,
    int Offset);