using ProductService.Application.Ports.Interfaces;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Dto;
using ProductService.Domain.Entities.Models;

namespace ProductService.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;

    private readonly IOrderItemRepository _itemRepository;

    private readonly IOrderHistoryRepository _historyRepository;

    public OrderService(
        IOrderRepository orderRepository,
        IOrderItemRepository itemRepository,
        IOrderHistoryRepository historyRepository)
    {
        _orderRepository = orderRepository;
        _itemRepository = itemRepository;
        _historyRepository = historyRepository;
    }

    public async Task<Order> CreateOrderAsync(
        CreateOrderDto createOrderDto,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (createOrderDto is null) throw new ArgumentException("Argument cant be null");

        var order = new Order(
            orderId: 0,
            orderState: createOrderDto.OrderState,
            orderCreatedAt: createOrderDto.OrderCreatedAt,
            orderCreatedBy: createOrderDto.OrderCreatedBy,
            orderItems: new List<OrderItem>());

        Order createdOrder = await _orderRepository.CreateAsync(order, cancellationToken);

        await _historyRepository.AddAsync(
            createdOrder.OrderId,
            OrderHistoryType.Created,
            new OrderCreatedPayload(createdOrder.OrderCreatedBy),
            cancellationToken);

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
            new OrderItemAddedPayload(orderItem.OrderItemId, orderItem.OrderItemQuantity),
            cancellationToken);

        if (existingItem is null) return await _itemRepository.AddAsync(orderItem, cancellationToken);

        orderItem.OrderItemQuantity += existingItem.OrderItemQuantity;

        return await _itemRepository.UpdateQuantityAsync(
            existingItem.OrderItemId,
            orderItem.OrderItemQuantity,
            cancellationToken);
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
            OrderHistoryType.ItemAdded,
            new OrderItemRemovedPayload(orderItemId),
            cancellationToken);

        if (item.OrderItemQuantity > 1)
        {
            await _itemRepository.UpdateQuantityAsync(
                item.OrderItemId,
                item.OrderItemQuantity--,
                cancellationToken);
        }

        await _itemRepository.SoftDeleteAsync(item.OrderItemId, cancellationToken);
    }

    public async Task SubmitOrderForProcessingAsync(long orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);

        if (order is null)
        {
            throw new ArgumentException($"Order with id {orderId} not found");
        }

        if (order.OrderState is OrderState.Completed or OrderState.Canceled)
        {
            throw new ArgumentException("Order already completed or canceled");
        }

        if (order.OrderState is OrderState.Processing)
        {
            throw new ArgumentException("Order already in processing");
        }

        if (order.Items.Count == 0)
        {
            throw new ArgumentException("Cannot submit empty order");
        }

        order.OrderState = OrderState.Processing;

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.Processing,
            new OrderProcessingPayload(),
            cancellationToken);

        await _orderRepository.UpdateStatusAsync(order.OrderId, OrderState.Processing, cancellationToken);
    }

    public async Task CompleteOrderAsync(long orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Order? order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            throw new ArgumentException($"Order with id {orderId} not found");
        }

        if (order.OrderState != OrderState.Processing)
        {
            throw new ArgumentException("Order should be in processing");
        }

        order.OrderState = OrderState.Processing;

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.Processing,
            new OrderCompletedPayload(DateTimeOffset.Now),
            cancellationToken);

        await _orderRepository.UpdateStatusAsync(order.OrderId, OrderState.Completed, cancellationToken);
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

        order.OrderState = OrderState.Canceled;

        await _historyRepository.AddAsync(
            order.OrderId,
            OrderHistoryType.Cancelled,
            new OrderCancelledPayload(),
            cancellationToken);

        await _orderRepository.UpdateStatusAsync(order.OrderId, OrderState.Completed, cancellationToken);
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