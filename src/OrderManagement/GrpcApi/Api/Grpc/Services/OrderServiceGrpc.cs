using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using GrpcApi.Api.Grpc.Mapping;
using GrpcApi.Api.Grpc.Protos;
using ProductService.Application.Ports.Interfaces;
using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace GrpcApi.Api.Grpc.Services;

public class OrderServiceGrpc : OrderService.OrderServiceBase
{
    private readonly IOrderService _orderService;

    public OrderServiceGrpc(IOrderService orderService)
    {
        _orderService = orderService;
    }

    public override async Task<OrderResponse> CreateOrder(
        CreateOrderRequest request,
        ServerCallContext context)
    {
        CreateOrderDto createOrderDto = request.ToDomain();
        Order order = await _orderService.CreateOrderAsync(createOrderDto, context.CancellationToken);
        return order.ToProto();
    }

    public override async Task<OrderItemResponse> AddItemToOrder(
        AddItemToOrderRequest request,
        ServerCallContext context)
    {
        OrderItemDto orderItemDto = request.ToDomain();
        OrderItem orderItem = await _orderService.AddItemToOrderAsync(orderItemDto, context.CancellationToken);
        return orderItem.ToProto();
    }

    public override async Task<Empty> RemoveItemFromOrder(
        RemoveItemFromOrderRequest request,
        ServerCallContext context)
    {
        await _orderService.RemoveItemFromOrderAsync(request.OrderItemId, context.CancellationToken);
        return new Empty();
    }

    public override async Task<Empty> SubmitOrderForProcessing(
        SubmitOrderRequest request,
        ServerCallContext context)
    {
        await _orderService.SubmitOrderForProcessingAsync(request.OrderId, context.CancellationToken);
        return new Empty();
    }

    public override async Task<Empty> CompleteOrder(
        CompleteOrderRequest request,
        ServerCallContext context)
    {
        await _orderService.CompleteOrderAsync(request.OrderId, context.CancellationToken);
        return new Empty();
    }

    public override async Task<Empty> CancelOrder(
        CancelOrderRequest request,
        ServerCallContext context)
    {
        await _orderService.CancelOrderAsync(request.OrderId, context.CancellationToken);
        return new Empty();
    }

    public override async Task<OrderHistoryResponse> GetOrderHistory(
        GetOrderHistoryRequest request,
        ServerCallContext context)
    {
        OrderHistoryType? kind = request.Kind == OrderHistoryTypeProto.OrderHistoryTypeUnspecified
            ? null
            : request.Kind.ToDomain();
        PaginatedResult<OrderHistoryLog> result = await _orderService.GetOrderHistoryAsync(
            request.OrderId,
            kind,
            request.Limit,
            request.Offset,
            context.CancellationToken);
        return result.ToProto();
    }
}