using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using LegacyOrderService.Models;
using LegacyOrderService.Configuration;

namespace LegacyOrderService.Data
{
    public class OrderRepository: IOrderRepository
    {

        private readonly string _connectionString;

        public OrderRepository(IOptions<DatabaseSettings> settings)
        {
            ArgumentNullException.ThrowIfNull(settings.Value.ConnectionString);
            _connectionString = settings.Value.ConnectionString;
        }
        public void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            // Enable WAL mode using a PRAGMA command
            using var pragmaCommand = connection.CreateCommand();
            pragmaCommand.CommandText = "PRAGMA journal_mode = WAL;";
            pragmaCommand.ExecuteNonQuery();

            using var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Orders (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    CustomerName TEXT NOT NULL,
                    ProductName TEXT NOT NULL,
                    Quantity INTEGER NOT NULL CHECK(Quantity > 0),
                    PriceInCents INTEGER NOT NULL CHECK(PriceInCents >= 0),
                    TotalInCents INTEGER NOT NULL CHECK(TotalInCents >= 0),
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT
                );
                CREATE INDEX IF NOT EXISTS IX_Orders_CustomerName ON Orders(CustomerName);
                CREATE INDEX IF NOT EXISTS IX_Orders_ProductName ON Orders(ProductName);
                CREATE INDEX IF NOT EXISTS IX_Orders_CreatedAt ON Orders(CreatedAt);
            ";
            command.ExecuteNonQuery();

        }
        public async Task SaveAsync(Order order, CancellationToken cancellationToken = default)
        {
            // Convert decimal to cents (INTEGER) for precise storage
            int priceInCents = (int)Math.Round(order.Price * 100, MidpointRounding.AwayFromZero);
            int totalInCents = (int)Math.Round(order.Total * 100, MidpointRounding.AwayFromZero);
            string createdAtIso8601 = order.CreatedAt.ToString("O"); // ISO 8601 format

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Orders (CustomerName, ProductName, Quantity, PriceInCents, TotalInCents, CreatedAt)
                VALUES (@CustomerName, @ProductName, @Quantity, @PriceInCents, @TotalInCents, @CreatedAt)";

            command.Parameters.AddWithValue("@CustomerName", order.CustomerName);
            command.Parameters.AddWithValue("@ProductName", order.ProductName);
            command.Parameters.AddWithValue("@Quantity", order.Quantity);
            command.Parameters.AddWithValue("@PriceInCents", priceInCents);
            command.Parameters.AddWithValue("@TotalInCents", totalInCents);
            command.Parameters.AddWithValue("@CreatedAt", createdAtIso8601);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}
