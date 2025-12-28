using System.Text.Json.Serialization;

namespace ProductService.Domain.Entities.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(OrderCreatedPayload), "created")]
[JsonDerivedType(typeof(OrderProcessingPayload), "processing")]
[JsonDerivedType(typeof(OrderCompletedPayload), "completed")]
[JsonDerivedType(typeof(OrderCancelledPayload), "cancelled")]
public abstract class OrderHistoryPayload
{
}