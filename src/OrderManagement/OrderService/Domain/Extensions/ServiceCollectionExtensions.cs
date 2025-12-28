using Kafka.Extensions;
using Kafka.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orders.Kafka.Contracts;
using OrderService.Domain.Interfaces;
using OrderService.Domain.Services;
using ProductService.Application.Ports.Interfaces;

namespace OrderService.Domain.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOrderServiceWithKafka(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddKafkaProducer<OrderCreationKey, OrderCreationValue>(configuration);

        services.AddScoped<IMessageHandler<OrderProcessingKey, OrderProcessingValue>, OrderProcessingHandler>();
        services.AddKafkaConsumer<OrderProcessingKey, OrderProcessingValue>(
            configuration,
            "order_processing");

        services.AddScoped<IOrderCreationProducer, OrderCreationProducer>();

        ServiceDescriptor? existingOrderService = services.FirstOrDefault(d => d.ServiceType == typeof(IOrderService));
        if (existingOrderService != null)
        {
            services.Remove(existingOrderService);
        }

        services.AddScoped<IOrderService, OrderServiceWithKafka>();

        return services;
    }
}