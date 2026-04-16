using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using LegacyOrderService.Models;
using LegacyOrderService.Data;
using LegacyOrderService.Configuration;

namespace LegacyOrderService
{
    static class Program
    {
        static async Task Main()
        {
            // Build configuration
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // Configure dependency injection
            var services = new ServiceCollection();

            // Configure logging
            services.AddLogging(builder =>
            {
                builder.AddConfiguration(configuration.GetSection("Logging"));
                builder.AddConsole();
            });

            // Bind configuration sections to strongly-typed options
            services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));
            services.Configure<ProductCatalogSettings>(configuration.GetSection(ProductCatalogSettings.SectionName));

            services.AddSingleton<IProductRepository, ProductRepository>();
            services.AddSingleton<IOrderRepository, OrderRepository>();
            await using var serviceProvider = services.BuildServiceProvider();

            // Resolve dependencies
            var productRepo = serviceProvider.GetRequiredService<IProductRepository>();
            var orderRepo = serviceProvider.GetRequiredService<IOrderRepository>();

            // Initialize database (creates schema if not exists)
            orderRepo.InitializeDatabase();

            Console.WriteLine("Welcome to Order Processor!");

            string name = GetRequiredInput("Enter customer name:");
            var (product, price) = await GetProductWithPriceAsync(productRepo);
            int qty = GetPositiveInteger("Enter quantity:");

            Console.WriteLine("Processing order...");

            var order = new Order
            {
                CustomerName = name,
                ProductName = product,
                Quantity = qty,
                Price = price
            };

            Console.WriteLine("Order complete!");
            Console.WriteLine("Customer: " + order.CustomerName);
            Console.WriteLine("Product: " + order.ProductName);
            Console.WriteLine("Quantity: " + order.Quantity);
            Console.WriteLine("Total: $" + order.Total);

            Console.WriteLine("Saving order to database...");
            await orderRepo.SaveAsync(order);
            Console.WriteLine("Done.");
        }

        // --- Helper Methods ---

        static string GetRequiredInput(string prompt)
        {
            while (true)
            {
                Console.WriteLine(prompt);
                string? input = Console.ReadLine();

                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }

                Console.WriteLine("Error: Input cannot be empty. Please try again.");
            }
        }

        static int GetPositiveInteger(string prompt)
        {
            while (true)
            {
                Console.WriteLine(prompt);
                string? input = Console.ReadLine();

                if (int.TryParse(input, out int value) && value > 0)
                {
                    return value;
                }

                Console.WriteLine("Error: Please enter a valid positive number.");
            }
        }

        static async Task<(string product, decimal price)> GetProductWithPriceAsync(IProductRepository repo)
        {
            while (true)
            {
                string product = GetRequiredInput("Enter product name:");
                try
                {
                    decimal price = await repo.GetPriceAsync(product);
                    return (product, price);
                }
                catch (KeyNotFoundException ex)
                {
                    Console.WriteLine(ex.Message);
                    Console.WriteLine("Please try again.\n");
                }

            }
        }
    }
}
