using Microsoft.Extensions.Logging;
using OrderService.Domain.Interfaces;
using ProductService.Application.Ports.Interfaces;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace OrderService.Domain.Services;

public class OrderServiceWithKafka : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderItemRepository _itemRepository;
    private readonly IOrderHistoryRepository _historyRepository;
    private readonly IOrderCreationProducer _producer;
    private readonly ILogger<OrderServiceWithKafka>? _logger;

    public OrderServiceWithKafka(
        IOrderRepository orderRepository,
        IOrderItemRepository itemRepository,
        IOrderHistoryRepository historyRepository,
        IOrderCreationProducer producer,
        ILogger<OrderServiceWithKafka>? logger = null)
    {
        _orderRepository = orderRepository;
        _itemRepository = itemRepository;
        _historyRepository = historyRepository;
        _producer = producer;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(
        CreateOrderDto createOrderDto,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger?.LogInformation(
            "CreateOrderAsync called with CreatedBy: {CreatedBy}",
            createOrderDto?.OrderCreatedBy);

        if (createOrderDto is null) throw new ArgumentException("Argument cant be null");

        var order = new Order(
            orderId: 0,
            orderState: createOrderDto.OrderState,
            orderCreatedAt: createOrderDto.OrderCreatedAt,
            orderCreatedBy: createOrderDto.OrderCreatedBy,
            orderItems: new List<OrderItem>());

        Order createdOrder = await _orderRepository.CreateAsync(order, cancellationToken);

        _logger?.LogInformation(
            "Order {OrderId} created, adding to history and publishing to Kafka",
            createdOrder.OrderId);

        await _historyRepository.AddAsync(
            createdOrder.OrderId,
            OrderHistoryType.Created,
            new OrderCreatedPayload(createdOrder.OrderCreatedBy),
            cancellationToken);

        try
        {
            await _producer.PublishOrderCreatedAsync(
                createdOrder.OrderId,
                createdOrder.OrderCreatedAt,
                createdOrder.OrderCreatedBy,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Failed to publish OrderCreated event for order {OrderId}",
                createdOrder.OrderId);
            throw;
        }

        return createdOrder;
    }

    public async Task<OrderItem> AddItemToOrderAsync(
        OrderItemDto orderItemDto,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (orderItemDto is null) throw new ArgumentException("Argument cant be null");

        Order? existingOrder = await _orderRepository.GetByIdAsync(orderItemDto.OrderId, cancellationToken);
        if (existingOrder is null)
        {
            throw new ArgumentException($"Order with id {orderItemDto.OrderId} does not exists");
        }

        if (existingOrder.OrderState is OrderState.Completed or OrderState.Canceled)
        {
            throw new ArgumentException($"Order  with id {orderItemDto.OrderId} already completed or canceled");
        }

        var orderItem = new OrderItem(
            orderItemDto.OrderItemId,
            orderItemDto.OrderId,
            orderItemDto.ProductId,
            orderItemDto.OrderItemQuantity);

        OrderItem? existingItem = existingOrder.Items.FirstOrDefault(i => i.OrderItemId == orderItemDto.OrderItemId);

        await _historyRepository.AddAsync(
            orderItem.OrderId,
            OrderHistoryType.ItemAdded,
            new OrderProcessingPayload(),
            cancellationToken);

        try
        {
            if (existingItem is null) return await _itemRepository.AddAsync(orderItem, cancellationToken);

            orderItem.OrderItemQuantity += existingItem.OrderItemQuantity;

            return await _itemRepository.UpdateQuantityAsync(
                existingItem.OrderItemId,
                orderItem.OrderItemQuantity,
                cancellationToken);
        }
        catch (Npgsql.PostgresException dbEx) when (dbEx.SqlState == "23503")
        {
            throw new ArgumentException($"Product with id {orderItemDto.ProductId} does not exist");
        }
    }

    public async Task RemoveItemFromOrderAsync(
        long orderItemId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        OrderItem? item = await _itemRepository.FindOrderItemByIdAsync(orderItemId, cancellationToken);
        if (item is null)
        {
            throw new ArgumentException($"Order item with id {orderItemId} does not exist");
        }

        Order? order = await _orderRepository.GetByIdAsync(item.OrderId, cancellationToken);
        if (order is null)
        {
            throw new ArgumentException($"Order with id {item.OrderId} not found");
        }

        if (order.OrderState is OrderState.Completed or OrderState.Canceled)
        {
            throw new ArgumentException($"Cannot remove items from completed or canceled order {order.OrderId}");
        }

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.ItemRemoved,
            new OrderProcessingPayload(),
            cancellationToken);

        if (item.OrderItemQuantity > 1)
        {
            await _itemRepository.UpdateQuantityAsync(
                item.OrderItemId,
                item.OrderItemQuantity - 1,
                cancellationToken);
        }
        else
        {
            await _itemRepository.SoftDeleteAsync(item.OrderItemId, cancellationToken);
        }
    }

    public async Task SubmitOrderForProcessingAsync(long orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            throw new ArgumentException($"Order with id {orderId} not found");
        }

        _logger?.LogInformation(
            "SubmitOrderForProcessingAsync: Order {OrderId} has {ItemCount} items",
            order.OrderId,
            order.Items?.Count ?? 0);

        if (order.OrderState is OrderState.Completed or OrderState.Canceled)
        {
            throw new ArgumentException("Order already completed or canceled");
        }

        if (order.OrderState is OrderState.Processing)
        {
            throw new ArgumentException("Order already in processing");
        }

        if (order.Items == null || order.Items.Count == 0)
        {
            _logger?.LogWarning(
                "Cannot submit order {OrderId}: Items is {ItemsNull} or Count is {ItemsCount}",
                order.OrderId,
                order.Items == null ? "null" : "not null",
                order.Items?.Count ?? 0);
            throw new ArgumentException("Cannot submit empty order");
        }

        order.OrderState = OrderState.Processing;

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);

        await _orderRepository.UpdateStatusAsync(order.OrderId, OrderState.Processing, cancellationToken);

        await _producer.PublishOrderSubmittedForProcessingAsync(
            order.OrderId,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }

    public Task CompleteOrderAsync(long orderId, CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("Order completion is only allowed through order processing events");
    }

    public async Task CancelOrderAsync(long orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            throw new ArgumentException($"Order with id {orderId} not found");
        }

        if (order.OrderState is OrderState.Canceled)
        {
            throw new ArgumentException("Order already canceled");
        }

        if (order.OrderState != OrderState.Created)
        {
            throw new ArgumentException("Order can only be canceled when in Created state");
        }

        order.OrderState = OrderState.Canceled;

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.Cancelled,
            new OrderCancelledPayload(),
            cancellationToken);

        await _orderRepository.UpdateStatusAsync(order.OrderId, OrderState.Canceled, cancellationToken);
    }

    public async Task<PaginatedResult<OrderHistoryLog>> GetOrderHistoryAsync(
        long orderId,
        OrderHistoryType? orderItemKind,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (limit <= 0) throw new ArgumentException("Limit must be > 0");

        if (offset < 0) throw new ArgumentException("Offset must be >= 0");

        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            throw new ArgumentException($"Order with id {orderId} not found");
        }

        return await _historyRepository.FindAsync(orderId, orderItemKind, limit, offset, cancellationToken);
    }
}