using GrpcApi.Api.Grpc.Protos;

namespace HttpGateway.Domain.GrpcClients;

public sealed class OrderGrpcClient : IOrderGrpcClient
{
    private readonly OrderService.OrderServiceClient _client;

    public OrderGrpcClient(OrderService.OrderServiceClient client)
    {
        _client = client;
    }

    public async Task<OrderResponse> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        return await _client.CreateOrderAsync(request, cancellationToken: cancellationToken);
    }

    public async Task AddItemToOrderAsync(
        AddItemToOrderRequest request,
        CancellationToken cancellationToken)
    {
        await _client.AddItemToOrderAsync(request, cancellationToken: cancellationToken);
    }

    public async Task SubmitOrderAsync(
        SubmitOrderRequest request,
        CancellationToken cancellationToken)
    {
        await _client.SubmitOrderForProcessingAsync(request, cancellationToken: cancellationToken);
    }

    public async Task CompleteOrderAsync(
        CompleteOrderRequest request,
        CancellationToken cancellationToken)
    {
        await _client.CompleteOrderAsync(request, cancellationToken: cancellationToken);
    }

    public async Task CancelOrderAsync(
        CancelOrderRequest request,
        CancellationToken cancellationToken)
    {
        await _client.CancelOrderAsync(request, cancellationToken: cancellationToken);
    }

    public async Task<OrderHistoryResponse> GetOrderHistoryAsync(
        GetOrderHistoryRequest request,
        CancellationToken cancellationToken)
    {
        return await _client.GetOrderHistoryAsync(request, cancellationToken: cancellationToken);
    }
}