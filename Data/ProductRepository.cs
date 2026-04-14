namespace LegacyOrderService.Data
{
    public class ProductRepository: IProductRepository
    {
        private readonly Dictionary<string, decimal> _productPrices = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Widget"] = 12.99m,
            ["Gadget"] = 15.49m,
            ["Doohickey"] = 8.75m
        };

        public decimal GetPrice(string productName)
        {
            // Simulate an expensive lookup
            Thread.Sleep(500);

            if (_productPrices.TryGetValue(productName, out var price))
                return price;

            throw new KeyNotFoundException($"Product '{productName}' not found. Available products: {string.Join(", ", _productPrices.Keys)}");
        }
    }
}
