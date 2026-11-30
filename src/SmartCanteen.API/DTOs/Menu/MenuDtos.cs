using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Menu;

public sealed class CategoryRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public required string CategoryName { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed class FoodItemRequest
{
    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public required string Name { get; init; }

    [StringLength(1000)]
    public string? Description { get; init; }

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal Price { get; init; }

    [StringLength(1000)]
    public string? ImageUrl { get; init; }

    [Range(1, 480)]
    public int PreparationTimeMinutes { get; init; }

    public bool IsAvailable { get; init; } = true;
    public bool IsActive { get; init; } = true;
}

public sealed class AvailabilityRequest
{
    public bool IsAvailable { get; init; }
}

public sealed record MenuCategoryResponse(
    int CategoryId,
    string CategoryName,
    string? Description,
    bool IsActive,
    int FoodItemCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record MenuItemResponse(
    int FoodItemId,
    int CategoryId,
    string CategoryName,
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl,
    int PreparationTimeMinutes,
    bool IsAvailable,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
