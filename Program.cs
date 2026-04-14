using LegacyOrderService.Models;
using LegacyOrderService.Data;

namespace LegacyOrderService
{
    static class Program
    {
        static void Main()
        {
            Console.WriteLine("Welcome to Order Processor!");

            string name = GetRequiredInput("Enter customer name:");

            var productRepo = new ProductRepository();

            var (product, price) = GetProductWithPrice(productRepo);

            int qty = GetPositiveInteger("Enter quantity:");

            Console.WriteLine("Processing order...");

            var order = new Order
            {
                CustomerName = name,
                ProductName = product,
                Quantity = qty,
                Price = price
            };

            decimal total = order.Quantity * order.Price;

            Console.WriteLine("\n--- Order Summary ---");
            Console.WriteLine("Customer: " + order.CustomerName);
            Console.WriteLine("Product: " + order.ProductName);
            Console.WriteLine("Quantity: " + order.Quantity);
            Console.WriteLine("Total: $" + total);

            Console.WriteLine("\nSaving order to database...");
            var repo = new OrderRepository();
            repo.Save(order);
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

        static (string product, decimal price) GetProductWithPrice(ProductRepository repo)
        {
            while (true)
            {
                string product = GetRequiredInput("Enter product name:");
                try
                {
                    decimal price = repo.GetPrice(product);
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
