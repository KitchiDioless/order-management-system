using Npgsql;
using ProductService.Application.Ports.Repositories;
using ProductService.Domain.Entities.Models;

namespace ProductService.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IConnectionProvider _connectionProvider;

    public ProductRepository(IConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    public async Task<Product> CreateAsync(Product product, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string sql = @"
            INSERT INTO products (product_name, product_price)
            VALUES (@ProductName, @ProductPrice)
            RETURNING product_id, product_name, product_price;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("ProductName", product.ProductName);
        command.Parameters.AddWithValue("ProductPrice", product.Money);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return MapRowToProduct(reader);
    }

    public async Task<Product?> GetByIdAsync(long productId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string sql =
            "SELECT product_id, product_name, product_price FROM products WHERE product_id = @ProductId;";

        await using var command = new NpgsqlCommand(sql, GetConnection());
        command.Parameters.AddWithValue("ProductId", productId);

        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken) ? MapRowToProduct(reader) : null;
    }

    public async Task<PaginatedResult<Product>> FindAsync(
        IEnumerable<long>? ids,
        decimal? minPrice,
        decimal? maxPrice,
        string? nameSubstring,
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        const string sql = @"
            SELECT product_id, product_name, product_price 
            FROM products 
            WHERE 
                (@Ids IS NULL OR product_id = ANY(@Ids)) AND
                (@MinPrice IS NULL OR product_price >= @MinPrice) AND
                (@MaxPrice IS NULL OR product_price <= @MaxPrice) AND
                (@NameSubstring IS NULL OR product_name ILIKE @NameSubstring)
            ORDER BY product_id 
            LIMIT @Limit OFFSET @Offset;

            SELECT COUNT(*) 
            FROM products
            WHERE 
                (@Ids IS NULL OR product_id = ANY(@Ids)) AND
                (@MinPrice IS NULL OR product_price >= @MinPrice) AND
                (@MaxPrice IS NULL OR product_price <= @MaxPrice) AND
                (@NameSubstring IS NULL OR product_name ILIKE @NameSubstring);
        ";

        await using var command = new NpgsqlCommand(sql, GetConnection());

        command.Parameters.AddWithValue("@Ids", ids?.Any() == true ? ids.ToArray() : DBNull.Value);
        command.Parameters.AddWithValue("@MinPrice", minPrice.HasValue ? minPrice.Value : DBNull.Value);
        command.Parameters.AddWithValue("@MaxPrice", maxPrice.HasValue ? maxPrice.Value : DBNull.Value);
        command.Parameters.AddWithValue(
            "@NameSubstring",
            !string.IsNullOrWhiteSpace(nameSubstring) ? $"%{nameSubstring}%" : DBNull.Value);

        command.Parameters.AddWithValue("@Limit", limit);
        command.Parameters.AddWithValue("@Offset", offset);

        var products = new List<Product>();
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            products.Add(MapRowToProduct(reader));
        }

        if (!await reader.NextResultAsync(cancellationToken))
        {
            return new PaginatedResult<Product>(products, products.Count);
        }

        await reader.ReadAsync(cancellationToken);
        long totalCount = reader.GetInt64(0);

        return new PaginatedResult<Product>(products, totalCount);
    }

    private static Product MapRowToProduct(NpgsqlDataReader reader)
    {
        return new Product(
            productId: reader.GetInt64(0),
            productName: reader.GetString(1),
            money: reader.GetDecimal(2));
    }

    private NpgsqlConnection GetConnection()
    {
        return _connectionProvider.GetConnection() as NpgsqlConnection
               ?? throw new InvalidOperationException("Connection provider returned invalid connection");
    }
}