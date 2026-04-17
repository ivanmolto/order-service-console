using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using LegacyOrderService.Configuration;

namespace LegacyOrderService.Data
{
    public class ProductRepository: IProductRepository
    {
        private readonly Dictionary<string, decimal> _productPrices;
        private readonly ILogger<ProductRepository> _logger;

        public ProductRepository(IOptions<ProductCatalogSettings> settings, ILogger<ProductRepository> logger)
        {
            ArgumentNullException.ThrowIfNull(settings.Value.Products);
            ArgumentNullException.ThrowIfNull(logger);

            // Ensure case-insensitive lookup
            _productPrices = new Dictionary<string, decimal>(settings.Value.Products, StringComparer.OrdinalIgnoreCase);
            _logger = logger;

            _logger.LogDebug(
                "ProductRepository initialized with {ProductCount} products",
                _productPrices.Count);
        }

        public async Task<decimal> GetPriceAsync(string productName, CancellationToken cancellationToken = default)
        {
            _logger.LogDebug("Looking up price for product: {ProductName}", productName);
            // Simulate an expensive lookup
            await Task.Delay(500, cancellationToken);

            if (_productPrices.TryGetValue(productName, out var price))
            {
                _logger.LogDebug(
                    "Product {ProductName} found with price {Price:C}",
                    productName, price);
                return price;
            }

            _logger.LogWarning(
                "Product {ProductName} not found. Available products: {AvailableProducts}",
                productName, string.Join(", ", _productPrices.Keys));

            throw new KeyNotFoundException($"Product '{productName}' not found. Available products: {string.Join(", ", _productPrices.Keys)}");
        }
    }
}
