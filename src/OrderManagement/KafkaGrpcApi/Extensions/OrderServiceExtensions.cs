namespace GrpcApi.Extensions;

public static class OrderServiceExtensions
{
    public static IServiceCollection AddProductServiceWithKafka(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddProductService(configuration);

        return services;
    }
}