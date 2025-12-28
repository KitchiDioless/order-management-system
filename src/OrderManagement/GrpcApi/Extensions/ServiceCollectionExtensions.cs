using Configurations.Configurations;
using FluentMigrator.Runner;
using GrpcApi.Api.Grpc.Interceptors;
using GrpcApi.Api.Grpc.Services;
using GrpcApi.Options;
using ProductService.Application.Ports.Interfaces;
using ProductService.Application.Ports.Repositories;
using ProductService.Application.Services;
using ProductService.Infrastructure.Repositories;
using Refit;

namespace GrpcApi.Extensions;

public static class ServiceCollectionExtensions
{
    public static IHostBuilder AddCustomConfiguration(
        this IHostBuilder hostBuilder,
        Action<ConfigurationSyncOptions>? configureOptions = null)
    {
        return hostBuilder
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                config.AddCustomConfigurationSource();
            })
            .ConfigureServices((context, services) =>
            {
                Action<ConfigurationSyncOptions>? optionsAction = configureOptions ?? (options =>
                {
                    options.UpdateInterval = TimeSpan.FromSeconds(10);
                    options.PageSize = 100;
                });
                services.AddCustomConfigurationServices(context.Configuration, optionsAction);
            });
    }

    public static IServiceCollection AddCustomConfigurationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<ConfigurationSyncOptions>? configureOptions = null)
    {
        services.AddSingleton<CustomConfigurationProvider>();
        services.Configure(configureOptions ?? (o => { }));
        services.AddSingleton<ConfigurationSyncService>();

        string baseAddress = configuration["ConfigurationService:BaseAddress"]
                             ?? throw new InvalidOperationException("ConfigurationService:BaseAddress not found");

        services.AddRefitClient<Client.Interfaces.IConfigurationsApiRefit>()
            .ConfigureHttpClient(c => c.BaseAddress = new Uri(baseAddress));

        services
            .AddScoped<Client.Interfaces.IConfigurationExportClient, Client.Implementation.RefitConfigurationClient>();

        return services;
    }

    public static IServiceCollection AddProductService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string connectionString = configuration["Database:ConnectionString"]
                                  ?? throw new InvalidOperationException("Database connection string not found");

        var dataSourceBuilder = new Npgsql.NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.MapEnum<ProductService.Domain.Entities.Models.OrderState>("order_state");
        dataSourceBuilder
            .MapEnum<ProductService.Domain.Entities.Models.OrderHistoryType>("order_history_item_kind");
        Npgsql.NpgsqlDataSource dataSource = dataSourceBuilder.Build();

        services.AddSingleton(dataSource);
        services.AddScoped<IConnectionProvider>(sp =>
            new ConnectionProvider(sp.GetRequiredService<Npgsql.NpgsqlDataSource>()));

        services.AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(ProductService.Infrastructure.Migrations.InitialSchema).Assembly)
                .For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole());

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderItemRepository, OrderItemRepository>();
        services.AddScoped<IOrderHistoryRepository, OrderHistoryRepository>();

        services.AddScoped<IMerchandiseService, MerchandiseService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }

    public static IServiceCollection AddGrpcServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<GrpcServerOptions>(configuration.GetSection(GrpcServerOptions.SectionName));

        services.AddGrpc(options =>
        {
            options.Interceptors.Add<ErrorHandlingInterceptor>();
            options.EnableDetailedErrors = configuration
                .GetSection(GrpcServerOptions.SectionName)
                .GetValue<bool>(nameof(GrpcServerOptions.EnableDetailedErrors));
        });

        services.AddScoped<OrderServiceGrpc>();
        services.AddScoped<MerchandiseServiceGrpc>();

        return services;
    }

    public static IWebHostBuilder ConfigureGrpcKestrel(
        this IWebHostBuilder webHostBuilder)
    {
        return webHostBuilder.ConfigureKestrel((context, options) =>
        {
            IConfiguration configuration = context.Configuration;

            GrpcServerOptions grpcServerOptions =
                configuration.GetSection(GrpcServerOptions.SectionName).Get<GrpcServerOptions>()
                ?? new GrpcServerOptions();

            var listenUri = new Uri(grpcServerOptions.ListenAddress);
            if (listenUri.Scheme == "http")
            {
                options.ListenAnyIP(
                    listenUri.Port,
                    listenOptions =>
                    {
                        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
                    });
            }
            else if (listenUri.Scheme == "https")
            {
                options.ListenAnyIP(
                    listenUri.Port,
                    listenOptions =>
                    {
                        listenOptions.UseHttps();
                    });
            }
        });
    }
}