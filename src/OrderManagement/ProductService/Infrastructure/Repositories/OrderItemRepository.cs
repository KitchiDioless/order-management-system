using Npgsql;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Models;

namespace ProductService.Infrastructure.Repositories;

public class OrderItemRepository : IOrderItemRepository
{
    private readonly IConnectionProvider _connectionProvider;

    public OrderItemRepository(IConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<OrderItem> AddAsync(OrderItem item, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO order_items (order_id, product_id, order_item_quantity, order_item_deleted)
            VALUES (@OrderId, @ProductId, @Quantity, false)
            RETURNING order_item_id, order_id, product_id, order_item_quantity, order_item_deleted;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("OrderId", item.OrderId);
        command.Parameters.AddWithValue("ProductId", item.ProductId);
        command.Parameters.AddWithValue("Quantity", item.OrderItemQuantity);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return MapRowToOrderItem(reader);
    }

    public async Task<OrderItem> UpdateQuantityAsync(
        long orderItemId,
        long newOrderItemQuantity,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE order_items SET order_item_quantity = @NewQuantity 
            WHERE order_item_id = @OrderItemId
            RETURNING order_item_id, order_id, product_id, order_item_quantity, order_item_deleted;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("NewQuantity", newOrderItemQuantity);
        command.Parameters.AddWithValue("OrderItemId", orderItemId);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return MapRowToOrderItem(reader);
    }

    public async Task<OrderItem?> FindOrderItemByIdAsync(
        long orderItemId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string sql =
            "SELECT order_item_id, order_id, product_id, order_item_quantity, order_item_deleted FROM order_items WHERE order_item_id = @OrderItemId;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("OrderItemId", orderItemId);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? MapRowToOrderItem(reader) : null;
    }

    public async Task SoftDeleteAsync(long orderItemId, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE order_items SET order_item_deleted = true WHERE order_item_id = @OrderItemId;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("OrderItemId", orderItemId);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static OrderItem MapRowToOrderItem(NpgsqlDataReader reader)
    {
        return new OrderItem(
            orderItemId: reader.GetInt64(0),
            orderId: reader.GetInt64(1),
            productId: reader.GetInt64(2),
            orderItemQuantity: reader.GetInt32(3),
            orderItemDeleted: reader.GetBoolean(4));
    }

    private NpgsqlConnection GetConnection()
    {
        return _connectionProvider.GetConnection() as NpgsqlConnection
               ?? throw new InvalidOperationException("Connection provider returned invalid connection");
    }
}