namespace SmartCanteen.API.Models;

public sealed class Review
{
    public int ReviewId { get; set; }
    public Guid UserId { get; set; }
    public int FoodItemId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
    public FoodItem FoodItem { get; set; } = null!;
}
