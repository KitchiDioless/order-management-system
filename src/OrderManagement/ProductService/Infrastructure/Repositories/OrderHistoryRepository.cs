using Npgsql;
using NpgsqlTypes;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Models;
using System.Text.Json;

namespace ProductService.Infrastructure.Repositories;

public class OrderHistoryRepository : IOrderHistoryRepository
{
    private readonly IConnectionProvider _connectionProvider;

    private readonly JsonSerializerOptions _jsonOptions;

    public OrderHistoryRepository(IConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
        _jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    }

    public async Task AddAsync(
        long orderId,
        OrderHistoryType historyType,
        OrderHistoryPayload payload,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO order_history (
                order_id,
                order_history_item_created_at,
                order_history_item_kind,
                order_history_item_payload
            )
            VALUES (@OrderId, @CreatedAt, @Kind, @Payload);
        ";

        await using var command = new NpgsqlCommand(sql, GetConnection());

        string payloadJson = JsonSerializer.Serialize(payload, _jsonOptions);

        command.Parameters.AddWithValue("OrderId", orderId);
        command.Parameters.AddWithValue("CreatedAt", DateTimeOffset.UtcNow);
        command.Parameters.AddWithValue("Kind", historyType);
        command.Parameters.Add(new NpgsqlParameter("Payload", NpgsqlDbType.Jsonb)
        {
            Value = payloadJson,
        });

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<PaginatedResult<OrderHistoryLog>> FindAsync(
        long orderId,
        OrderHistoryType? historyType,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        string sql;
        await using var command = new NpgsqlCommand();

        if (historyType.HasValue)
        {
            sql = @"
                SELECT 
                    order_history_item_created_at,
                    order_history_item_kind,
                    order_history_item_payload
                FROM order_history
                WHERE
                    order_id = @OrderId AND
                    order_history_item_kind = @Kind
                ORDER BY order_history_item_created_at DESC
                LIMIT @Limit OFFSET @Offset;
            ";
            command.Parameters.AddWithValue("Kind", historyType.Value);
        }
        else
        {
            sql = @"
                SELECT 
                    order_history_item_created_at,
                    order_history_item_kind,
                    order_history_item_payload
                FROM order_history
                WHERE
                    order_id = @OrderId
                ORDER BY order_history_item_created_at DESC
                LIMIT @Limit OFFSET @Offset;
            ";
        }

        command.CommandText = sql;
        command.Connection = GetConnection();
        command.Parameters.AddWithValue("OrderId", orderId);
        command.Parameters.AddWithValue("Limit", limit);
        command.Parameters.AddWithValue("Offset", offset);

        var items = new List<OrderHistoryLog>();

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            DateTimeOffset createdAt = reader.GetFieldValue<DateTimeOffset>(0);
            OrderHistoryType kind = reader.GetFieldValue<OrderHistoryType>(1);
            string payloadJson = reader.GetString(2);

            items.Add(new OrderHistoryLog(
                createdAt: createdAt,
                kind: kind,
                message: payloadJson));
        }

        return new PaginatedResult<OrderHistoryLog>(items, items.Count);
    }

    private NpgsqlConnection GetConnection()
    {
        return _connectionProvider.GetConnection() as NpgsqlConnection
               ?? throw new InvalidOperationException("Connection provider returned invalid connection");
    }
}