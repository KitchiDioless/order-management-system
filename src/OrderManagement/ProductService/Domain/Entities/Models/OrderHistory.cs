namespace ProductService.Domain.Entities.Models;

public class OrderHistory(
    long orderHistoryItemId,
    long orderId,
    DateTimeOffset orderHistoryItemCreatedAt,
    OrderHistoryType orderHistoryType,
    OrderHistoryPayload orderHistoryItemPayload)
{
    public long OrderHistoryItemId { get; set; } = orderHistoryItemId;

    public long OrderId { get; set; } = orderId;

    public DateTimeOffset OrderHistoryItemCreatedAt { get; set; } = orderHistoryItemCreatedAt;

    public OrderHistoryType OrderHistoryType { get; set; } = orderHistoryType;

    public OrderHistoryPayload OrderHistoryItemPayload { get; set; } = orderHistoryItemPayload;
}