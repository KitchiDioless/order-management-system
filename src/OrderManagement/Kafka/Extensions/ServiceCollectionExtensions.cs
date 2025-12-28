using Kafka.Implementation;
using Kafka.Interfaces;
using Kafka.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kafka.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKafkaProducer<TKey, TValue>(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = "Kafka:Producer")
        where TKey : Google.Protobuf.IMessage<TKey>
        where TValue : Google.Protobuf.IMessage<TValue>, new()
    {
        services.Configure<KafkaProducerOptions>(configuration.GetSection(sectionName));
        services.AddSingleton<IKafkaProducer<TKey, TValue>>(sp =>
        {
            Microsoft.Extensions.Options.IOptions<KafkaProducerOptions> options =
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KafkaProducerOptions>>();
            Microsoft.Extensions.Logging.ILogger<KafkaProducer<TKey, TValue>>? logger =
                sp.GetService<Microsoft.Extensions.Logging.ILogger<KafkaProducer<TKey, TValue>>>();

            return new KafkaProducer<TKey, TValue>(options, logger);
        });

        return services;
    }

    public static IServiceCollection AddKafkaConsumer<TKey, TValue>(
        this IServiceCollection services,
        IConfiguration configuration,
        string topic,
        string sectionName = "Kafka:Consumer")
        where TValue : Google.Protobuf.IMessage<TValue>, new()
        where TKey : Google.Protobuf.IMessage<TKey>, new()
    {
        services.Configure<KafkaConsumerOptions>(configuration.GetSection(sectionName));
        services.AddSingleton<IHostedService>(sp =>
        {
            Microsoft.Extensions.Options.IOptions<KafkaConsumerOptions> options =
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KafkaConsumerOptions>>();
            Microsoft.Extensions.Logging.ILogger<KafkaConsumerService<TKey, TValue>> logger =
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<KafkaConsumerService<TKey, TValue>>>();

            return new KafkaConsumerService<TKey, TValue>(sp, options, logger, topic);
        });

        return services;
    }
}