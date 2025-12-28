using KafkaHttpGateway.Extensions;
using KafkaHttpGateway.Middleware;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:7001");

builder.Host.AddCustomConfiguration();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "HTTP Gateway API",
            Version = "v1",
            Description = "HTTP Gateway",
        });
});

builder.Services.AddGrpcClients(builder.Configuration);
builder.Services.AddHttpGatewayServices();

WebApplication app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseRouting();

app.UseMiddleware<GrpcExceptionHandlingMiddleware>();

app.UseAuthorization();
app.MapControllers();

app.Run();