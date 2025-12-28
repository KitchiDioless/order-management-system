using Google.Protobuf.WellKnownTypes;
using Kafka.Interfaces;
using Microsoft.Extensions.Logging;
using Orders.Kafka.Contracts;
using OrderService.Domain.Interfaces;

namespace OrderService.Domain.Services;

public class OrderCreationProducer : IOrderCreationProducer
{
    private const string OrderCreationTopic = "order_creation";

    private readonly IKafkaProducer<OrderCreationKey, OrderCreationValue> _producer;
    private readonly ILogger<OrderCreationProducer>? _logger;

    public OrderCreationProducer(
        IKafkaProducer<OrderCreationKey, OrderCreationValue> producer,
        ILogger<OrderCreationProducer>? logger = null)
    {
        _producer = producer;
        _logger = logger;
    }

    public async Task PublishOrderCreatedAsync(
        long orderId,
        DateTimeOffset createdAt,
        string createdBy,
        CancellationToken cancellationToken = default)
    {
        _logger?.LogInformation(
            "Publishing OrderCreated event for order {OrderId} to topic {Topic}",
            orderId,
            OrderCreationTopic);

        var key = new OrderCreationKey { OrderId = orderId };

        var value = new OrderCreationValue
        {
            OrderCreated = new OrderCreationValue.Types.OrderCreated
            {
                OrderId = orderId,
                CreatedAt = Timestamp.FromDateTimeOffset(createdAt),
            },
        };

        try
        {
            await _producer.ProduceAsync(OrderCreationTopic, key, value, cancellationToken);
            _logger?.LogInformation(
                "Successfully published OrderCreated event for order {OrderId}",
                orderId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Failed to publish OrderCreated event for order {OrderId}",
                orderId);
            throw;
        }
    }

    public async Task PublishOrderSubmittedForProcessingAsync(
        long orderId,
        DateTimeOffset submittedAt,
        CancellationToken cancellationToken = default)
    {
        _logger?.LogInformation(
            "Publishing OrderSubmittedForProcessing event for order {OrderId} to topic {Topic}",
            orderId,
            OrderCreationTopic);

        var key = new OrderCreationKey { OrderId = orderId };
        var value = new OrderCreationValue
        {
            OrderProcessingStarted = new OrderCreationValue.Types.OrderProcessingStarted
            {
                OrderId = orderId,
                StartedAt = Timestamp.FromDateTimeOffset(submittedAt),
            },
        };

        try
        {
            await _producer.ProduceAsync(
                OrderCreationTopic,
                key,
                value,
                cancellationToken);
            _logger?.LogInformation(
                "Successfully published OrderSubmittedForProcessing event for order {OrderId}",
                orderId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Failed to publish OrderSubmittedForProcessing event for order {OrderId}",
                orderId);
            throw;
        }
    }
}