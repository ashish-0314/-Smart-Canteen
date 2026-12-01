using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Reviews;

public sealed class UpsertReviewRequest
{
    [Range(1, int.MaxValue)]
    public int FoodItemId { get; init; }

    [Range(1, 5)]
    public int Rating { get; init; }

    [StringLength(1000)]
    public string? Comment { get; init; }
}

public sealed record ReviewResponse(
    int ReviewId,
    Guid UserId,
    string ReviewerName,
    int FoodItemId,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record FoodReviewSummaryResponse(
    int FoodItemId,
    double AverageRating,
    int ReviewCount);

public sealed record FoodReviewsDetailResponse(
    int FoodItemId,
    double AverageRating,
    int ReviewCount,
    IReadOnlyList<ReviewResponse> Reviews);
