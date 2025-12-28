using Npgsql;
using ProductService.Application.Ports.Repositories;
using System.Data.Common;

namespace ProductService.Infrastructure.Repositories;

public class ConnectionProvider : IConnectionProvider, IDisposable, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private NpgsqlConnection? _connection;

    public ConnectionProvider(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
    }

    public DbConnection GetConnection()
    {
        if (_connection is null)
        {
            _connection = _dataSource.CreateConnection();
            _connection.Open();
        }

        return _connection;
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}