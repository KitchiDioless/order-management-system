using Google.Protobuf.WellKnownTypes;
using GrpcApi.Api.Grpc.Protos;
using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace GrpcApi.Api.Grpc.Mapping;

public static class GrpcMappingExtensions
{
    public static OrderStateProto ToProto(this OrderState orderState)
    {
        return orderState switch
        {
            OrderState.Created => OrderStateProto.OrderStateCreated,
            OrderState.Processing => OrderStateProto.OrderStateProcessing,
            OrderState.Completed => OrderStateProto.OrderStateCompleted,
            OrderState.Canceled => OrderStateProto.OrderStateCancelled,
            _ => OrderStateProto.OrderStateUnspecified,
        };
    }

    public static OrderState ToDomain(this OrderStateProto orderState)
    {
        return orderState switch
        {
            OrderStateProto.OrderStateCreated => OrderState.Created,
            OrderStateProto.OrderStateProcessing => OrderState.Processing,
            OrderStateProto.OrderStateCompleted => OrderState.Completed,
            OrderStateProto.OrderStateCancelled => OrderState.Canceled,
            OrderStateProto.OrderStateUnspecified => throw new ArgumentException($"Unknown order state: {orderState}"),
            _ => throw new ArgumentException($"Unknown order state: {orderState}"),
        };
    }

    public static OrderHistoryTypeProto ToProto(this OrderHistoryType kind)
    {
        return kind switch
        {
            OrderHistoryType.Created => OrderHistoryTypeProto.OrderHistoryTypeCreated,
            OrderHistoryType.ItemAdded => OrderHistoryTypeProto.OrderHistoryTypeItemAdded,
            OrderHistoryType.ItemRemoved => OrderHistoryTypeProto.OrderHistoryTypeItemRemoved,
            OrderHistoryType.Processing =>
                OrderHistoryTypeProto.OrderHistoryTypeProcessing,
            OrderHistoryType.Completed =>
                OrderHistoryTypeProto.OrderHistoryTypeCompleted,
            OrderHistoryType.Cancelled =>
                OrderHistoryTypeProto.OrderHistoryTypeCanceled,
            _ => OrderHistoryTypeProto.OrderHistoryTypeUnspecified,
        };
    }

    public static OrderHistoryType ToDomain(this OrderHistoryTypeProto kind)
    {
        return kind switch
        {
            OrderHistoryTypeProto.OrderHistoryTypeCreated => OrderHistoryType.Created,
            OrderHistoryTypeProto.OrderHistoryTypeItemAdded => OrderHistoryType.ItemAdded,
            OrderHistoryTypeProto.OrderHistoryTypeItemRemoved => OrderHistoryType.ItemRemoved,
            OrderHistoryTypeProto.OrderHistoryTypeProcessing => OrderHistoryType.Processing,
            OrderHistoryTypeProto.OrderHistoryTypeCanceled => OrderHistoryType.Cancelled,
            OrderHistoryTypeProto.OrderHistoryTypeCompleted => OrderHistoryType.Completed,
            OrderHistoryTypeProto.OrderHistoryTypeUnspecified => throw new ArgumentException(
                $"Unknown order history kind: {kind}"),
            _ => throw new ArgumentException($"Unknown order history kind: {kind}"),
        };
    }

    public static Timestamp ToTimestamp(this DateTimeOffset dateTime)
    {
        return Timestamp.FromDateTimeOffset(dateTime);
    }

    public static CreateOrderDto ToDomain(this CreateOrderRequest request)
    {
        return new CreateOrderDto(
            OrderId: 0,
            OrderState: request.OrderState.ToDomain(),
            OrderCreatedAt: request.OrderCreatedAt.ToDateTimeOffset(),
            OrderCreatedBy: request.OrderCreatedBy);
    }

    public static OrderItemDto ToDomain(this AddItemToOrderRequest request)
    {
        return new OrderItemDto(
            OrderItemId: 0,
            OrderId: request.OrderId,
            ProductId: request.ProductId,
            OrderItemQuantity: request.Quantity);
    }

    public static CreateProductDto ToDomain(this CreateProductRequest request)
    {
        return new CreateProductDto(
            ProductId: 0,
            ProductName: request.ProductName,
            Money: (decimal)request.Money);
    }

    public static OrderResponse ToProto(this Order order)
    {
        var response = new OrderResponse
        {
            OrderId = order.OrderId,
            OrderState = order.OrderState.ToProto(),
            OrderCreatedAt = order.OrderCreatedAt.ToTimestamp(),
            OrderCreatedBy = order.OrderCreatedBy,
        };

        foreach (OrderItem item in order.Items)
        {
            response.Items.Add(item.ToProto());
        }

        return response;
    }

    public static OrderItemResponse ToProto(this OrderItem item)
    {
        return new OrderItemResponse
        {
            OrderItemId = item.OrderItemId,
            OrderId = item.OrderId,
            ProductId = item.ProductId,
            Quantity = item.OrderItemQuantity,
        };
    }

    public static ProductResponse ToProto(this Product product)
    {
        return new ProductResponse
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Money = (double)product.Money,
        };
    }

    public static OrderHistoryResponse ToProto(this PaginatedResult<OrderHistoryLog> result)
    {
        var response = new OrderHistoryResponse
        {
            TotalCount = result.TotalCount,
        };

        foreach (OrderHistoryLog log in result.Items)
        {
            response.Items.Add(log.ToProto());
        }

        return response;
    }

    public static OrderHistoryLogResponse ToProto(this OrderHistoryLog log)
    {
        return new OrderHistoryLogResponse
        {
            CreatedAt = log.CreatedAt.ToTimestamp(),
            Kind = log.Kind.ToProto(),
            Message = log.Message,
        };
    }
}