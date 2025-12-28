using Npgsql;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Models;

namespace ProductService.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IConnectionProvider _connectionProvider;

    public OrderRepository(IConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO orders (order_state, order_created_at, order_created_by)
            VALUES (@State, @CreatedAt, @CreatedBy)
            RETURNING order_id, order_state, order_created_at, order_created_by;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("State", order.OrderState);
        command.Parameters.AddWithValue("CreatedAt", order.OrderCreatedAt);
        command.Parameters.AddWithValue("CreatedBy", order.OrderCreatedBy);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return MapRowToOrder(reader);
    }

    public async Task UpdateStatusAsync(
        long orderId,
        OrderState newStatus,
        CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE orders SET order_state = @NewStatus WHERE order_id = @OrderId;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("NewStatus", newStatus);
        command.Parameters.AddWithValue("OrderId", orderId);

        int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException(
                $"Failed to update order {orderId} status to {newStatus}: order not found or no changes made");
        }
    }

    public async Task<Order?> GetByIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string sql =
            "SELECT order_id, order_state, order_created_at, order_created_by FROM orders WHERE order_id = @OrderId;";

        NpgsqlConnection connection = GetConnection();

        long foundOrderId;
        OrderState orderState;
        DateTimeOffset orderCreatedAt;
        string orderCreatedBy;

        await using (var command = new NpgsqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("OrderId", orderId);

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            foundOrderId = reader.GetInt64(0);
            orderState = reader.GetFieldValue<OrderState>(1);
            orderCreatedAt = reader.GetFieldValue<DateTimeOffset>(2);
            orderCreatedBy = reader.GetString(3);
        }

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        List<OrderItem> items = await LoadOrderItemsAsync(orderId, connection, cancellationToken);

        return new Order(
            orderId: foundOrderId,
            orderState: orderState,
            orderCreatedAt: orderCreatedAt,
            orderCreatedBy: orderCreatedBy,
            orderItems: items);
    }

    private static Order MapRowToOrder(NpgsqlDataReader reader)
    {
        return new Order(
            orderId: reader.GetInt64(0),
            orderState: reader.GetFieldValue<OrderState>(1),
            orderCreatedAt: reader.GetFieldValue<DateTimeOffset>(2),
            orderCreatedBy: reader.GetString(3),
            orderItems: new List<OrderItem>());
    }

    private async Task<List<OrderItem>> LoadOrderItemsAsync(
        long orderId,
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT order_item_id, order_id, product_id, order_item_quantity, order_item_deleted 
            FROM order_items 
            WHERE order_id = @OrderId AND order_item_deleted = false;";

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("OrderId", orderId);

        var items = new List<OrderItem>();

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new OrderItem(
                orderItemId: reader.GetInt64(0),
                orderId: reader.GetInt64(1),
                productId: reader.GetInt64(2),
                orderItemQuantity: reader.GetInt32(3),
                orderItemDeleted: reader.GetBoolean(4)));
        }

        return items;
    }

    private NpgsqlConnection GetConnection()
    {
        return _connectionProvider.GetConnection() as NpgsqlConnection
               ?? throw new InvalidOperationException("Connection provider returned invalid connection");
    }
}