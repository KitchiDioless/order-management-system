using FluentMigrator.Runner;

namespace GrpcApi.Infrastructure;

public sealed class MigrationRunner
{
    private readonly WebApplication _app;

    public MigrationRunner(WebApplication app)
    {
        _app = app;
    }

    public void Apply()
    {
        using IServiceScope scope = _app.Services.CreateScope();

        try
        {
            IMigrationRunner runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Migration error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            throw;
        }
    }
}