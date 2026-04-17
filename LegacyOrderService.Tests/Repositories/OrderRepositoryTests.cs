using Xunit;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using LegacyOrderService.Configuration;
using LegacyOrderService.Data;
using LegacyOrderService.Models;

namespace LegacyOrderService.Tests.Repositories;

public class OrderRepositoryTests : IDisposable
{
    private readonly SqliteConnection _keepAliveConnection;
    private readonly OrderRepository _sut;


    public OrderRepositoryTests()
    {
        // Use a named, shared in-memory database.
        // Cache=Shared allows multiple connection objects to access the same in-memory DB.
        // The unique name prevents test pollution between parallel test runs.
        var testDbName = $"TestDb_{Guid.NewGuid():N}";
        var connectionString = $"Data Source={testDbName};Mode=Memory;Cache=Shared";

        // Open a master connection and keep it open.
        // As long as this stays open, the shared in-memory DB stays alive.
        _keepAliveConnection = new SqliteConnection(connectionString);
        _keepAliveConnection.Open();

        // Create the schema on the shared database (matches production schema)
        CreateSchema();

        // Configure the REAL repository with the shared connection string
        var settings = new DatabaseSettings { ConnectionString = connectionString };

        _sut = new OrderRepository(
            Options.Create(settings),
            NullLogger<OrderRepository>.Instance
        );
    }

    private void CreateSchema()
    {
        // This schema MUST match the production schema in OrderRepository.InitializeDatabase()
        using var command = _keepAliveConnection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE Orders (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CustomerName TEXT NOT NULL,
                ProductName TEXT NOT NULL,
                Quantity INTEGER NOT NULL CHECK(Quantity > 0),
                PriceInCents INTEGER NOT NULL CHECK(PriceInCents >= 0),
                TotalInCents INTEGER NOT NULL CHECK(TotalInCents >= 0),
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT
            );
            CREATE INDEX IX_Orders_CustomerName ON Orders(CustomerName);
            CREATE INDEX IX_Orders_ProductName ON Orders(ProductName);
            CREATE INDEX IX_Orders_CreatedAt ON Orders(CreatedAt);
        ";
        command.ExecuteNonQuery();
    }

    [Fact]
    public async Task SaveAsync_ValidOrder_InsertsIntoDatabase()
    {
        // Arrange
        var order = new Order
        {
            CustomerName = "John Doe",
            ProductName = "Widget",
            Quantity = 3,
            Price = 12.99m
        };

        // Act
        await _sut.SaveAsync(order);

        // Assert
        var count = await GetOrderCount();
        count.Should().Be(1);
    }

    [Fact]
    public async Task SaveAsync_ValidOrder_StoresCorrectDataWithCentsConversion()
    {
        // Arrange
        var order = new Order
        {
            CustomerName = "Jane Smith",
            ProductName = "Gadget",
            Quantity = 5,
            Price = 15.49m  // Should be stored as 1549 cents
        };

        // Act
        await _sut.SaveAsync(order);

        // Assert
        var (savedOrder, priceInCents, totalInCents) = await GetLastOrderWithCents();

        savedOrder.CustomerName.Should().Be("Jane Smith");
        savedOrder.ProductName.Should().Be("Gadget");
        savedOrder.Quantity.Should().Be(5);

        // Verify cents conversion
        priceInCents.Should().Be(1549);  // 15.49 * 100
        totalInCents.Should().Be(7745);  // 15.49 * 5 * 100 = 77.45 * 100

        // Verify decimal conversion back
        savedOrder.Price.Should().Be(15.49m);
    }

    [Fact]
    public async Task SaveAsync_MultipleOrders_AllPersisted()
    {
        // Arrange
        var order1 = new Order { CustomerName = "Customer1", ProductName = "Widget", Quantity = 1, Price = 10.00m };
        var order2 = new Order { CustomerName = "Customer2", ProductName = "Gadget", Quantity = 2, Price = 20.00m };
        var order3 = new Order { CustomerName = "Customer3", ProductName = "Doohickey", Quantity = 3, Price = 30.00m };

        // Act
        await _sut.SaveAsync(order1);
        await _sut.SaveAsync(order2);
        await _sut.SaveAsync(order3);

        // Assert
        var count = await GetOrderCount();
        count.Should().Be(3);
    }

    [Fact]
    public async Task SaveAsync_OrderWithTimestamp_StoresCreatedAt()
    {
        // Arrange
        var order = new Order
        {
            CustomerName = "Time Test",
            ProductName = "Widget",
            Quantity = 1,
            Price = 9.99m
        };

        // Act
        await _sut.SaveAsync(order);

        // Assert
        var createdAt = await GetLastOrderCreatedAt();
        createdAt.Should().NotBeNullOrEmpty();

        // Verify it's a valid ISO 8601 timestamp
        DateTime.TryParse(createdAt, out var parsedDate).Should().BeTrue();
        parsedDate.Should().BeCloseTo(DateTime.Now, TimeSpan.FromMinutes(1));
    }

    #region Helper Methods

    private async Task<int> GetOrderCount()
    {
        await using var command = _keepAliveConnection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Orders";
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private async Task<(Order order, int priceInCents, int totalInCents)> GetLastOrderWithCents()
    {
        await using var command = _keepAliveConnection.CreateCommand();
        command.CommandText = @"
            SELECT CustomerName, ProductName, Quantity, PriceInCents, TotalInCents
            FROM Orders
            ORDER BY Id DESC
            LIMIT 1";

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        var priceInCents = reader.GetInt32(3);
        var totalInCents = reader.GetInt32(4);

        var order = new Order
        {
            CustomerName = reader.GetString(0),
            ProductName = reader.GetString(1),
            Quantity = reader.GetInt32(2),
            Price = priceInCents / 100m  // Convert cents back to decimal
        };

        return (order, priceInCents, totalInCents);
    }

    private async Task<string> GetLastOrderCreatedAt()
    {
        await using var command = _keepAliveConnection.CreateCommand();
        command.CommandText = "SELECT CreatedAt FROM Orders ORDER BY Id DESC LIMIT 1";
        var result = await command.ExecuteScalarAsync();
        return result?.ToString() ?? string.Empty;
    }

    #endregion

    public void Dispose()
    {
        _keepAliveConnection.Dispose();
    }
}
