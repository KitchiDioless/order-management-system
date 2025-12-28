using GrpcApi.Api.Grpc.Protos;

namespace HttpGateway.Domain.GrpcClients;

public interface IOrderGrpcClient
{
    Task<OrderResponse> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken);

    Task AddItemToOrderAsync(
        AddItemToOrderRequest request,
        CancellationToken cancellationToken);

    Task SubmitOrderAsync(
        SubmitOrderRequest request,
        CancellationToken cancellationToken);

    Task CompleteOrderAsync(
        CompleteOrderRequest request,
        CancellationToken cancellationToken);

    Task CancelOrderAsync(
        CancelOrderRequest request,
        CancellationToken cancellationToken);

    Task<OrderHistoryResponse> GetOrderHistoryAsync(
        GetOrderHistoryRequest request,
        CancellationToken cancellationToken);
}