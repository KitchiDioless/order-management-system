using GrpcApi.Api.Grpc.Protos;
using KafkaHttpGateway.Domain.Errors;
using KafkaHttpGateway.Domain.GrpcClients;
using KafkaHttpGateway.Domain.Mapping;
using Microsoft.AspNetCore.Mvc;
using HttpAddItemToOrderRequest = KafkaHttpGateway.Domain.Orders.AddItemToOrderRequest;
using HttpBusinessLogicErrorDetails = KafkaHttpGateway.Domain.Errors.BusinessLogicErrorDetails;
using HttpCreateOrderRequest = KafkaHttpGateway.Domain.Orders.CreateOrderRequest;
using HttpNotFoundErrorDetails = KafkaHttpGateway.Domain.Errors.NotFoundErrorDetails;
using HttpOrderResponse = KafkaHttpGateway.Domain.Orders.OrderResponse;
using HttpValidationErrorDetails = KafkaHttpGateway.Domain.Errors.ValidationErrorDetails;

namespace KafkaHttpGateway.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderGrpcClient _orderClient;

    public OrdersController(IOrderGrpcClient orderClient)
    {
        _orderClient = orderClient;
    }

    /// <summary>
    /// Create new order.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(HttpOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<HttpOrderResponse>> CreateOrder(
        [FromBody] HttpCreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        CreateOrderRequest grpcRequest = request.ToGrpc();
        OrderResponse response = await _orderClient.CreateOrderAsync(grpcRequest, cancellationToken: cancellationToken);

        HttpOrderResponse httpResponse = response.ToHttp();

        return CreatedAtAction(nameof(GetOrderHistory), new { orderId = httpResponse.OrderId }, httpResponse);
    }

    /// <summary>
    /// Add product to order.
    /// </summary>
    [HttpPost("{orderId:long}/items")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddItemToOrder(
        long orderId,
        [FromBody] HttpAddItemToOrderRequest request,
        CancellationToken cancellationToken)
    {
        AddItemToOrderRequest grpcRequest = request.ToGrpc(orderId);
        await _orderClient.AddItemToOrderAsync(grpcRequest, cancellationToken: cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Set order status to process.
    /// </summary>
    [HttpPost("{orderId:long}/submit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SubmitOrder(long orderId, CancellationToken cancellationToken)
    {
        var grpcRequest = new SubmitOrderRequest { OrderId = orderId };
        await _orderClient.SubmitOrderAsync(grpcRequest, cancellationToken: cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Set order status to canceled. Only allowed for orders in Created state.
    /// </summary>
    [HttpPost("{orderId:long}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelOrder(long orderId, CancellationToken cancellationToken)
    {
        var grpcRequest = new CancelOrderRequest { OrderId = orderId };
        await _orderClient.CancelOrderAsync(grpcRequest, cancellationToken: cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Get order history.
    /// </summary>
    [HttpGet("{orderId:long}/history")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationErrorDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(HttpBusinessLogicErrorDetails), StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(typeof(HttpNotFoundErrorDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetOrderHistory(
        long orderId,
        [FromQuery] int limit = 10,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var grpcRequest = new GetOrderHistoryRequest
        {
            OrderId = orderId,
            Limit = limit,
            Offset = offset,
            Kind = OrderHistoryTypeProto.OrderHistoryTypeUnspecified,
        };

        OrderHistoryResponse response =
            await _orderClient.GetOrderHistoryAsync(grpcRequest, cancellationToken: cancellationToken);

        return Ok(response);
    }
}