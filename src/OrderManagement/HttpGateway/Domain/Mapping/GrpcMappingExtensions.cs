using Google.Protobuf.WellKnownTypes;
using HttpGateway.Domain.Orders;
using GrpcAddItemToOrderRequest = GrpcApi.Api.Grpc.Protos.AddItemToOrderRequest;
using GrpcCreateOrderRequest = GrpcApi.Api.Grpc.Protos.CreateOrderRequest;
using GrpcCreateProductRequest = GrpcApi.Api.Grpc.Protos.CreateProductRequest;
using GrpcOrderResponseProto = GrpcApi.Api.Grpc.Protos.OrderResponse;
using GrpcOrderStateProto = GrpcApi.Api.Grpc.Protos.OrderStateProto;
using GrpcProductResponseProto = GrpcApi.Api.Grpc.Protos.ProductResponse;
using HttpAddItemToOrderRequest = HttpGateway.Domain.Orders.AddItemToOrderRequest;
using HttpCreateOrderRequest = HttpGateway.Domain.Orders.CreateOrderRequest;
using HttpCreateProductRequest = HttpGateway.Domain.Products.CreateProductRequest;
using HttpOrderResponse = HttpGateway.Domain.Orders.OrderResponse;
using HttpProductResponse = HttpGateway.Domain.Products.ProductResponse;

namespace HttpGateway.Domain.Mapping;

public static class GrpcMappingExtensions
{
    public static GrpcCreateOrderRequest ToGrpc(this HttpCreateOrderRequest request)
    {
        GrpcOrderStateProto state = request.OrderState switch
        {
            OrderStateDto.Created => GrpcOrderStateProto.OrderStateCreated,
            OrderStateDto.Processing => GrpcOrderStateProto.OrderStateProcessing,
            OrderStateDto.Completed => GrpcOrderStateProto.OrderStateCompleted,
            OrderStateDto.Canceled => GrpcOrderStateProto.OrderStateCancelled,
            _ => GrpcOrderStateProto.OrderStateUnspecified,
        };

        return new GrpcCreateOrderRequest
        {
            OrderState = state,
            OrderCreatedAt = Timestamp.FromDateTimeOffset(request.OrderCreatedAt),
            OrderCreatedBy = request.OrderCreatedBy,
        };
    }

    public static HttpOrderResponse ToHttp(this GrpcOrderResponseProto response)
    {
        OrderStateDto state = response.OrderState switch
        {
            GrpcOrderStateProto.OrderStateCreated => OrderStateDto.Created,
            GrpcOrderStateProto.OrderStateProcessing => OrderStateDto.Processing,
            GrpcOrderStateProto.OrderStateCompleted => OrderStateDto.Completed,
            GrpcOrderStateProto.OrderStateCancelled => OrderStateDto.Canceled,
            GrpcOrderStateProto.OrderStateUnspecified => throw new NotImplementedException(),
            _ => OrderStateDto.Created,
        };

        return new HttpOrderResponse
        {
            OrderId = response.OrderId,
            OrderState = state,
            OrderCreatedAt = response.OrderCreatedAt.ToDateTimeOffset(),
            OrderCreatedBy = response.OrderCreatedBy,
        };
    }

    public static GrpcAddItemToOrderRequest ToGrpc(this HttpAddItemToOrderRequest request, long orderId)
    {
        return new GrpcAddItemToOrderRequest
        {
            OrderId = orderId,
            ProductId = request.ProductId,
            Quantity = request.Quantity,
        };
    }

    public static GrpcCreateProductRequest ToGrpc(this HttpCreateProductRequest request)
    {
        return new GrpcCreateProductRequest
        {
            ProductName = request.ProductName,
            Money = (double)request.Price,
        };
    }

    public static HttpProductResponse ToHttp(this GrpcProductResponseProto response)
    {
        return new HttpProductResponse
        {
            ProductId = response.ProductId,
            ProductName = response.ProductName,
            Price = (decimal)response.Money,
        };
    }
}