using ProductService.Application.Ports.Interfaces;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Services;

public class MerchandiseService : IMerchandiseService
{
    private readonly IProductRepository _productRepository;

    public MerchandiseService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<Product> CreateProductAsync(
        CreateProductDto createProductDto,
        CancellationToken cancellationToken)
    {
        if (createProductDto.ProductId != 0)
        {
            Product? existingProduct =
                await _productRepository.GetByIdAsync(createProductDto.ProductId, cancellationToken);
            if (existingProduct is not null)
            {
                throw new ArgumentException($"Product with id {createProductDto.ProductId} already exists");
            }
        }

        var product = new Product(
            productId: createProductDto.ProductId,
            productName: createProductDto.ProductName,
            money: createProductDto.Money);

        return await _productRepository.CreateAsync(product, cancellationToken);
    }
}