using Configurations.Configurations;
using HttpGateway.Domain.GrpcClients;
using HttpGateway.Middleware;
using GrpcMerchandiseServiceClient = GrpcApi.Api.Grpc.Protos.MerchandiseService.MerchandiseServiceClient;
using GrpcOrderServiceClient = GrpcApi.Api.Grpc.Protos.OrderService.OrderServiceClient;

namespace HttpGateway.Extensions;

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
            ?? "http://localhost:5002";

        services.AddGrpcClient<GrpcOrderServiceClient>(options =>
        {
            options.Address = new Uri(orderServiceAddress);
        });

        services.AddGrpcClient<GrpcMerchandiseServiceClient>(options =>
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