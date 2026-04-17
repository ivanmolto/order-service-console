using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using LegacyOrderService.Models;
using LegacyOrderService.Configuration;

namespace LegacyOrderService.Data
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<OrderRepository> _logger;

        public OrderRepository(
            IOptions<DatabaseSettings> settings,
            ILogger<OrderRepository> logger)
        {
            // Kept your warning-free code!
            ArgumentNullException.ThrowIfNull(settings.Value.ConnectionString);
            ArgumentNullException.ThrowIfNull(logger);

            _connectionString = settings.Value.ConnectionString;
            _logger = logger;
        }

        // Kept your schema auto-generation!
        public void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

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
            // Log at the start of the process
            _logger.LogDebug(
                "Saving order for {CustomerName}: {ProductName} x {Quantity} @ {Price:C}",
                order.CustomerName, order.ProductName, order.Quantity, order.Price);

            try
            {

                int priceInCents = (int)Math.Round(order.Price * 100, MidpointRounding.AwayFromZero);
                int totalInCents = (int)Math.Round(order.Total * 100, MidpointRounding.AwayFromZero);
                string createdAtIso8601 = order.CreatedAt.ToString("O");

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

                // Log success!
                _logger.LogInformation(
                    "Order saved successfully for {CustomerName}: {ProductName} x {Quantity}, Total: {Total:C}",
                    order.CustomerName, order.ProductName, order.Quantity, order.Total);
            }
            catch (SqliteException ex)
            {
                // Log database-specific errors
                _logger.LogError(
                    ex,
                    "Failed to save order for {CustomerName}: {ProductName}",
                    order.CustomerName, order.ProductName);
                throw; // Rethrow so the application still knows it failed
            }
        }
    }
}
