using Microsoft.Extensions.Options;
using LegacyOrderService.Configuration;

namespace LegacyOrderService.Data
{
    public class ProductRepository: IProductRepository
    {
        private readonly Dictionary<string, decimal> _productPrices;

        public ProductRepository(IOptions<ProductCatalogSettings> settings)
        {
            ArgumentNullException.ThrowIfNull(settings.Value.Products);
            // Ensure case-insensitive lookup
            _productPrices = new Dictionary<string, decimal>(settings.Value.Products, StringComparer.OrdinalIgnoreCase);
        }

        public async Task<decimal> GetPriceAsync(string productName, CancellationToken cancellationToken = default)
        {
            // Simulate an expensive lookup
            await Task.Delay(500, cancellationToken);

            if (_productPrices.TryGetValue(productName, out var price))
                return price;

            throw new KeyNotFoundException($"Product '{productName}' not found. Available products: {string.Join(", ", _productPrices.Keys)}");
        }
    }
}
