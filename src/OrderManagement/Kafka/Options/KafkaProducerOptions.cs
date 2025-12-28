namespace Kafka.Options;

public class KafkaProducerOptions
{
    public string BootstrapServers { get; set; } = "localhost:9092";

    public Dictionary<string, string> ProducerConfig { get; } = new();
}