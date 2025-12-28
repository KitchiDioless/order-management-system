using GrpcApi.Api.Grpc.Services;
using GrpcApi.Extensions;
using GrpcApi.Infrastructure;
using OrderService.Domain.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.AddCustomConfiguration();
new DatabaseConfigurationLoader(builder).LoadFromDatabase();
builder.WebHost.ConfigureGrpcKestrel();

builder.Services.AddProductServiceWithKafka(builder.Configuration);
builder.Services.AddOrderServiceWithKafka(builder.Configuration);
builder.Services.AddGrpcServices(builder.Configuration);

WebApplication app = builder.Build();

new MigrationRunner(app).Apply();

app.MapGrpcService<OrderServiceGrpc>();
app.MapGrpcService<MerchandiseServiceGrpc>();

app.Run();