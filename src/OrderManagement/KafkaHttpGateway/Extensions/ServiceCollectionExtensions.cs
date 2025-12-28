using Configurations.Configurations;
using KafkaHttpGateway.Domain.GrpcClients;
using KafkaHttpGateway.Middleware;
using GrpcOrderServiceClient = GrpcApi.Api.Grpc.Protos.OrderService.OrderServiceClient;

namespace KafkaHttpGateway.Extensions;

public static class ServiceCollectionExtensions
{
    public static IHostBuilder AddCustomConfiguration(
        this IHostBuilder hostBuilder,
        Action<ConfigurationSyncOptions>? configureOptions = null)
    {
        return hostBuilder
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddCustomConfigurationSource();
            })
            .ConfigureServices((context, services) =>
            {
                services.AddCustomConfigurationServices(configureOptions: configureOptions ?? (options =>
                {
                    options.UpdateInterval = TimeSpan.FromSeconds(10);
                    options.PageSize = 100;
                }));
            });
    }

    public static IServiceCollection AddGrpcClients(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string orderServiceAddress =
            configuration["Grpc:OrderServiceAddress"]
            ?? "http://127.0.0.1:5002";

        services.AddGrpcClient<GrpcOrderServiceClient>(options =>
        {
            options.Address = new Uri(orderServiceAddress);
        });

        services.AddScoped<IOrderGrpcClient, OrderGrpcClient>();

        return services;
    }

    public static IServiceCollection AddHttpGatewayServices(this IServiceCollection services)
    {
        services.AddTransient<GrpcExceptionHandlingMiddleware>();

        return services;
    }
}