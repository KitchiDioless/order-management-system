using Grpc.Core;
using GrpcApi.Api.Grpc.Mapping;
using GrpcApi.Api.Grpc.Protos;
using ProductService.Application.Ports.Interfaces;
using ProductService.Domain.Entities.Dto;

namespace GrpcApi.Api.Grpc.Services;

public class MerchandiseServiceGrpc : MerchandiseService.MerchandiseServiceBase
{
    private readonly IMerchandiseService _merchandiseService;

    public MerchandiseServiceGrpc(IMerchandiseService merchandiseService)
    {
        _merchandiseService = merchandiseService;
    }

    public override async Task<ProductResponse> CreateProduct(
        CreateProductRequest request,
        ServerCallContext context)
    {
        CreateProductDto createProductDto = request.ToDomain();
        ProductService.Domain.Entities.Models.Product product =
            await _merchandiseService.CreateProductAsync(createProductDto, context.CancellationToken);
        return product.ToProto();
    }
}