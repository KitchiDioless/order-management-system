using GrpcApi.Api.Grpc.Protos;
using HttpGateway.Domain.Errors;
using HttpGateway.Domain.Mapping;
using Microsoft.AspNetCore.Mvc;
using GrpcMerchandiseServiceClient = GrpcApi.Api.Grpc.Protos.MerchandiseService.MerchandiseServiceClient;
using HttpBusinessLogicErrorDetails = HttpGateway.Domain.Errors.BusinessLogicErrorDetails;
using HttpCreateProductRequest = HttpGateway.Domain.Products.CreateProductRequest;
using HttpNotFoundErrorDetails = HttpGateway.Domain.Errors.NotFoundErrorDetails;
using HttpProductResponse = HttpGateway.Domain.Products.ProductResponse;
using HttpValidationErrorDetails = HttpGateway.Domain.Errors.ValidationErrorDetails;

namespace HttpGateway.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly GrpcMerchandiseServiceClient _merchandiseClient;

    public ProductsController(GrpcMerchandiseServiceClient merchandiseClient)
    {
        _merchandiseClient = merchandiseClient;
    }

    /// <summary>
    /// Create new product.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(HttpProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<HttpProductResponse>> CreateProduct(
        [FromBody] HttpCreateProductRequest request,
        CancellationToken cancellationToken)
    {
        CreateProductRequest grpcRequest = request.ToGrpc();
        ProductResponse response =
            await _merchandiseClient.CreateProductAsync(grpcRequest, cancellationToken: cancellationToken);

        HttpProductResponse httpResponse = response.ToHttp();

        return CreatedAtAction(nameof(CreateProduct), new { id = httpResponse.ProductId }, httpResponse);
    }
}