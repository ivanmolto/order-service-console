namespace LegacyOrderService.Configuration
{
    public class ProductCatalogSettings
    {
        public const string SectionName = "ProductCatalog";

        public Dictionary<string, decimal> Products { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
