using Kafka.Interfaces;
using Microsoft.Extensions.Logging;
using Orders.Kafka.Contracts;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Models;

namespace OrderService.Domain.Services;

public class OrderProcessingHandler : IMessageHandler<OrderProcessingKey, OrderProcessingValue>
{
    private readonly IOrderHistoryRepository _historyRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly ILogger<OrderProcessingHandler> _logger;

    public OrderProcessingHandler(
        IOrderHistoryRepository historyRepository,
        IOrderRepository orderRepository,
        ILogger<OrderProcessingHandler> logger)
    {
        _historyRepository = historyRepository;
        _orderRepository = orderRepository;
        _logger = logger;
    }

    public async Task HandleAsync(
        IReadOnlyCollection<Message<OrderProcessingKey, OrderProcessingValue>> messages,
        CancellationToken cancellationToken = default)
    {
        foreach (Message<OrderProcessingKey, OrderProcessingValue> message in messages)
        {
            try
            {
                await ProcessMessageAsync(message.Key.OrderId, message.Value, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Operation was canceled (e.g., during application shutdown) - this is expected
                _logger.LogInformation("Processing order {OrderId} was canceled", message.Key.OrderId);
                throw; // Re-throw to allow proper cancellation propagation
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing order {OrderId}", message.Key.OrderId);
            }
        }
    }

    private async Task ProcessMessageAsync(
        long orderId,
        OrderProcessingValue message,
        CancellationToken cancellationToken)
    {
        switch (message.EventCase)
        {
            case OrderProcessingValue.EventOneofCase.ApprovalReceived:
                await HandleApprovalReceived(message.ApprovalReceived, cancellationToken);
                break;
            case OrderProcessingValue.EventOneofCase.PackingStarted:
                await HandlePackingStarted(message.PackingStarted, cancellationToken);
                break;
            case OrderProcessingValue.EventOneofCase.PackingFinished:
                await HandlePackingFinished(message.PackingFinished, cancellationToken);
                break;
            case OrderProcessingValue.EventOneofCase.DeliveryStarted:
                await HandleDeliveryStarted(message.DeliveryStarted, cancellationToken);
                break;
            case OrderProcessingValue.EventOneofCase.DeliveryFinished:
                await HandleDeliveryFinished(message.DeliveryFinished, cancellationToken);
                break;
        }
    }

    private async Task HandleApprovalReceived(
        OrderProcessingValue.Types.OrderApprovalReceived approval,
        CancellationToken cancellationToken)
    {
        await AddHistoryAsync(
            approval.OrderId,
            "Approval received",
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);

        if (!approval.IsApproved)
        {
            _logger.LogWarning("Order {OrderId} was not approved, canceling order", approval.OrderId);
            await CancelOrderAsync(approval.OrderId, "Order was not approved", cancellationToken);
        }
    }

    private async Task HandlePackingStarted(
        OrderProcessingValue.Types.OrderPackingStarted packing,
        CancellationToken cancellationToken)
    {
        await AddHistoryAsync(
            packing.OrderId,
            "Packing started",
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);
    }

    private async Task HandlePackingFinished(
        OrderProcessingValue.Types.OrderPackingFinished packing,
        CancellationToken cancellationToken)
    {
        await AddHistoryAsync(
            packing.OrderId,
            "Packing finished",
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);

        if (!packing.IsFinishedSuccessfully)
        {
            string reason = packing.FailureReason ?? "Packing failed";
            _logger.LogWarning("Order {OrderId} packing failed: {Reason}, canceling order", packing.OrderId, reason);
            await CancelOrderAsync(packing.OrderId, reason, cancellationToken);
        }
    }

    private async Task HandleDeliveryStarted(
        OrderProcessingValue.Types.OrderDeliveryStarted delivery,
        CancellationToken cancellationToken)
    {
        await AddHistoryAsync(
            delivery.OrderId,
            "Delivery started",
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);
    }

    private async Task HandleDeliveryFinished(
        OrderProcessingValue.Types.OrderDeliveryFinished delivery,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "HandleDeliveryFinished: Processing delivery finished for order {OrderId}, IsFinishedSuccessfully: {IsFinished}",
            delivery.OrderId,
            delivery.IsFinishedSuccessfully);

        await AddHistoryAsync(
            delivery.OrderId,
            "Delivery finished",
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);

        if (delivery.IsFinishedSuccessfully)
        {
            _logger.LogInformation(
                "Order {OrderId} delivery completed successfully, completing order",
                delivery.OrderId);
            await CompleteOrderAsync(delivery.OrderId, delivery.FinishedAt.ToDateTimeOffset(), cancellationToken);
        }
        else
        {
            string reason = delivery.FailureReason ?? "Delivery failed";
            _logger.LogWarning("Order {OrderId} delivery failed: {Reason}, canceling order", delivery.OrderId, reason);
            await CancelOrderAsync(delivery.OrderId, reason, cancellationToken);
        }
    }

    private async Task CompleteOrderAsync(long orderId, DateTimeOffset completedAt, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("CompleteOrderAsync: Starting completion for order {OrderId}", orderId);

            Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
            if (order == null)
            {
                _logger.LogWarning("Order {OrderId} not found, cannot complete", orderId);
                return;
            }

            _logger.LogInformation("CompleteOrderAsync: Order {OrderId} current state: {State}", orderId, order.OrderState);

            if (order.OrderState == OrderState.Completed)
            {
                _logger.LogInformation("Order {OrderId} is already completed", orderId);
                return;
            }

            _logger.LogInformation("CompleteOrderAsync: Updating order {OrderId} status to Completed", orderId);
            await _orderRepository.UpdateStatusAsync(orderId, OrderState.Completed, cancellationToken);

            _logger.LogInformation("CompleteOrderAsync: Adding Completed history for order {OrderId}", orderId);
            await _historyRepository.AddAsync(
                orderId,
                OrderHistoryType.Completed,
                new OrderCompletedPayload(completedAt),
                cancellationToken);

            _logger.LogInformation("Order {OrderId} successfully completed", orderId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CompleteOrderAsync: Error completing order {OrderId}", orderId);
            throw;
        }
    }

    private async Task CancelOrderAsync(long orderId, string reason, CancellationToken cancellationToken)
    {
        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order == null)
        {
            _logger.LogWarning("Order {OrderId} not found, cannot cancel", orderId);
            return;
        }

        if (order.OrderState == OrderState.Canceled)
        {
            _logger.LogInformation("Order {OrderId} is already canceled", orderId);
            return;
        }

        await _orderRepository.UpdateStatusAsync(orderId, OrderState.Canceled, cancellationToken);
        await _historyRepository.AddAsync(
            orderId,
            OrderHistoryType.Cancelled,
            new OrderCancelledPayload(),
            cancellationToken);

        _logger.LogInformation("Order {OrderId} canceled due to: {Reason}", orderId, reason);
    }

    private async Task AddHistoryAsync(
        long orderId,
        string message,
        OrderHistoryType type,
        OrderHistoryPayload payload,
        CancellationToken cancellationToken)
    {
        await _historyRepository.AddAsync(orderId, type, payload, cancellationToken);
    }
}