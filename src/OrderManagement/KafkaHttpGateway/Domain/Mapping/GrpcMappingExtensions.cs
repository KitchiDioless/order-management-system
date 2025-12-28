using Google.Protobuf.WellKnownTypes;
using KafkaHttpGateway.Domain.Orders;
using GrpcAddItemToOrderRequest = GrpcApi.Api.Grpc.Protos.AddItemToOrderRequest;
using GrpcCreateOrderRequest = GrpcApi.Api.Grpc.Protos.CreateOrderRequest;
using GrpcOrderResponseProto = GrpcApi.Api.Grpc.Protos.OrderResponse;
using GrpcOrderStateProto = GrpcApi.Api.Grpc.Protos.OrderStateProto;
using HttpAddItemToOrderRequest = KafkaHttpGateway.Domain.Orders.AddItemToOrderRequest;
using HttpCreateOrderRequest = KafkaHttpGateway.Domain.Orders.CreateOrderRequest;
using HttpOrderResponse = KafkaHttpGateway.Domain.Orders.OrderResponse;

namespace KafkaHttpGateway.Domain.Mapping;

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
}