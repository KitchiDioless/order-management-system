using Confluent.Kafka;
using Google.Protobuf;
using Kafka.Interfaces;
using Kafka.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kafka.Implementation;

public class KafkaConsumerService<TKey, TValue> : BackgroundService
    where TValue : IMessage<TValue>, new()
    where TKey : IMessage<TKey>, new()
{
    private readonly IConsumer<TKey, TValue> _consumer;
    private readonly IServiceProvider _serviceProvider;
    private readonly KafkaConsumerOptions _options;
    private readonly ILogger<KafkaConsumerService<TKey, TValue>> _logger;
    private readonly string _topic;

    public KafkaConsumerService(
        IServiceProvider serviceProvider,
        IOptions<KafkaConsumerOptions> options,
        ILogger<KafkaConsumerService<TKey, TValue>> logger,
        string topic)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
        _topic = topic;

        _logger.LogInformation(
            "Initializing Kafka consumer for topic {Topic} with BootstrapServers: {BootstrapServers}",
            topic,
            _options.BootstrapServers);

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
        };

        foreach ((string key, string value) in _options.ConsumerConfig)
        {
            config.Set(key, value);
        }

        ConsumerBuilder<TKey, TValue>? builder = new ConsumerBuilder<TKey, TValue>(config)
            .SetKeyDeserializer(new ProtobufDeserializer<TKey>())
            .SetValueDeserializer(new ProtobufDeserializer<TValue>());

        _consumer = builder.Build();
    }

    public override void Dispose()
    {
        _consumer?.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);

        try
        {
            _consumer.Subscribe(_topic);
            _logger.LogInformation("Subscribed to topic {Topic}", _topic);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to subscribe to topic {Topic}", _topic);
            return;
        }

        var batch = new List<Interfaces.Message<TKey, TValue>>();
        DateTimeOffset lastBatchTime = DateTimeOffset.UtcNow;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    ConsumeResult<TKey, TValue> result = _consumer.Consume(TimeSpan.FromSeconds(1));

                    if (result != null && !result.IsPartitionEOF && result.Message.Value != null)
                    {
                        var message = new Interfaces.Message<TKey, TValue>(
                            result.Message.Key ?? throw new InvalidOperationException(),
                            result.Message.Value,
                            result.Message.Timestamp.UtcDateTime);

                        batch.Add(message);

                        if (batch.Count >= _options.BatchSize ||
                            DateTimeOffset.UtcNow - lastBatchTime >= _options.BatchTimeout)
                        {
                            await ProcessBatchAsync(batch, stoppingToken);
                            batch.Clear();
                            lastBatchTime = DateTimeOffset.UtcNow;
                        }
                    }
                    else if (batch.Count > 0 &&
                             DateTimeOffset.UtcNow - lastBatchTime >= _options.BatchTimeout)
                    {
                        await ProcessBatchAsync(batch, stoppingToken);
                        batch.Clear();
                        lastBatchTime = DateTimeOffset.UtcNow;
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected during shutdown
                    break;
                }
                catch (ConsumeException ex)
                {
                    if (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
                    {
                        _logger.LogWarning(
                            "Topic {Topic} does not exist yet. Waiting for topic creation...",
                            _topic);
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    }
                    else
                    {
                        _logger.LogError(ex, "Error consuming message from topic {Topic}", _topic);
                    }
                }
            }
        }
        finally
        {
            if (batch.Count > 0 && !stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessBatchAsync(batch, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Expected during shutdown - ignore
                }
            }

            _consumer.Close();
        }
    }

    private async Task ProcessBatchAsync(
        List<Interfaces.Message<TKey, TValue>> batch,
        CancellationToken cancellationToken)
    {
        using IServiceScope scope = _serviceProvider.CreateScope();
        IMessageHandler<TKey, TValue> handler =
            scope.ServiceProvider.GetRequiredService<IMessageHandler<TKey, TValue>>();

        try
        {
            await handler.HandleAsync(batch, cancellationToken);
            _consumer.Commit();
        }
        catch (OperationCanceledException)
        {
            // Operation was canceled (e.g., during application shutdown) - this is expected
            _logger.LogInformation("Processing batch of {Count} messages was canceled", batch.Count);
            throw; // Re-throw to allow proper cancellation propagation
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing batch of {Count} messages", batch.Count);
        }
    }
}