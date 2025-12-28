using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Ports.Interfaces;

public interface IMerchandiseService
{
    Task<Product> CreateProductAsync(CreateProductDto createProductDto, CancellationToken cancellationToken = default);
}