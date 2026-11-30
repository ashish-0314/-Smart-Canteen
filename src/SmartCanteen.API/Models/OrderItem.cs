namespace SmartCanteen.API.Models;

public sealed class OrderItem
{
    public int OrderItemId { get; set; }
    public Guid OrderId { get; set; }
    public int FoodItemId { get; set; }
    public required string FoodItemName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public int PreparationTimeMinutes { get; set; }
    public string? Customization { get; set; }
    public Order Order { get; set; } = null!;
    public FoodItem FoodItem { get; set; } = null!;
}
