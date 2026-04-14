namespace LegacyOrderService.Models
{
    public class Order
    {
        public int Id { get; set; }
        public required string CustomerName { get; init; }
        public required string ProductName { get; init; }
        public int Quantity { get; init; }
        public decimal Price { get; init; }

        public decimal Total => Quantity * Price;

        // Timestamps for audit trail
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; init; }
    }
}
