namespace Kafka.Options;

public class KafkaConsumerOptions
{
    public string BootstrapServers { get; set; } = "localhost:9092";

    public string GroupId { get; set; } = string.Empty;

    public int BatchSize { get; set; } = 10;

    public TimeSpan BatchTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public Dictionary<string, string> ConsumerConfig { get; } = new();
}