using Confluent.Kafka;
using Google.Protobuf;
using Kafka.Interfaces;
using Kafka.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kafka.Implementation;

public class KafkaProducer<TKey, TValue> : IKafkaProducer<TKey, TValue>, IDisposable
    where TKey : IMessage<TKey>
    where TValue : IMessage<TValue>
{
    private readonly IProducer<TKey, TValue> _producer;
    private readonly IOptions<KafkaProducerOptions> _options;
    private readonly ILogger<KafkaProducer<TKey, TValue>>? _logger;

    public KafkaProducer(
        IOptions<KafkaProducerOptions> options,
        ILogger<KafkaProducer<TKey, TValue>>? logger = null)
    {
        _options = options;
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = _options.Value.BootstrapServers,
        };

        foreach ((string key, string value) in _options.Value.ProducerConfig)
        {
            config.Set(key, value);
        }

        var builder = new ProducerBuilder<TKey, TValue>(config);
        builder.SetKeySerializer(new ProtobufSerializer<TKey>());
        builder.SetValueSerializer(new ProtobufSerializer<TValue>());

        builder.SetErrorHandler((producer, error) =>
        {
            _logger?.LogError(
                "Kafka producer error: {ErrorCode} - {ErrorReason}",
                error.Code,
                error.Reason);
        });

        builder.SetLogHandler((producer, logMessage) =>
        {
            _logger?.Log(
                logMessage.Level switch
                {
                    SyslogLevel.Emergency or SyslogLevel.Alert or SyslogLevel.Critical or SyslogLevel.Error => LogLevel
                        .Error,
                    SyslogLevel.Warning => LogLevel.Warning,
                    SyslogLevel.Notice or SyslogLevel.Info => LogLevel.Information,
                    SyslogLevel.Debug => LogLevel.Debug,
                    _ => LogLevel.Trace,
                },
                "Kafka producer log: {Message}",
                logMessage.Message);
        });

        _producer = builder.Build();

        _logger?.LogInformation(
            "Kafka producer initialized with BootstrapServers: {BootstrapServers}",
            _options.Value.BootstrapServers);
    }

    public async Task ProduceAsync(string topic, TKey? key, TValue value, CancellationToken cancellationToken = default)
    {
        var message = new Confluent.Kafka.Message<TKey, TValue>
        {
            Key = key ?? throw new ArgumentNullException(nameof(key)),
            Value = value,
        };

        try
        {
            _logger?.LogDebug(
                "Producing message to topic {Topic} with key {Key}",
                topic,
                key);

            DeliveryResult<TKey, TValue> result = await _producer.ProduceAsync(topic, message, cancellationToken);

            _logger?.LogInformation(
                "Message produced to topic {Topic}, partition {Partition}, offset {Offset}",
                result.Topic,
                result.Partition,
                result.Offset);
        }
        catch (ProduceException<TKey, TValue> ex)
        {
            _logger?.LogError(
                ex,
                "Error producing message to topic {Topic}: {ErrorCode} - {ErrorReason}",
                topic,
                ex.Error.Code,
                ex.Error.Reason);
            throw;
        }
    }

    public void Dispose()
    {
        _producer.Dispose();
    }
}