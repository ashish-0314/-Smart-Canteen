using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Reviews;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class ReviewService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IReviewService
{
    public async Task<IReadOnlyList<FoodReviewSummaryResponse>> GetAllSummariesAsync(CancellationToken cancellationToken)
    {
        var grouped = await dbContext.Reviews
            .AsNoTracking()
            .GroupBy(review => review.FoodItemId)
            .Select(group => new
            {
                FoodItemId = group.Key,
                Average = group.Average(r => (double)r.Rating),
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);

        return grouped
            .Select(item => new FoodReviewSummaryResponse(
                item.FoodItemId,
                Math.Round(item.Average, 1),
                item.Count))
            .ToList();
    }

    public async Task<FoodReviewsDetailResponse> GetByFoodItemAsync(
        int foodItemId,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.FoodItems
            .AsNoTracking()
            .AnyAsync(item => item.FoodItemId == foodItemId && item.IsActive, cancellationToken);
        if (!exists)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Food item was not found.");
        }

        var reviews = await dbContext.Reviews
            .AsNoTracking()
            .Include(review => review.User)
            .Where(review => review.FoodItemId == foodItemId)
            .OrderByDescending(review => review.UpdatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        var count = reviews.Count;
        var average = count > 0 ? Math.Round(reviews.Average(review => (double)review.Rating), 1) : 0.0;

        return new FoodReviewsDetailResponse(
            foodItemId,
            average,
            count,
            reviews.Select(Map).ToList());
    }

    public async Task<ReviewResponse> UpsertAsync(
        Guid userId,
        UpsertReviewRequest request,
        CancellationToken cancellationToken)
    {
        var itemExists = await dbContext.FoodItems
            .AsNoTracking()
            .AnyAsync(item => item.FoodItemId == request.FoodItemId && item.IsActive, cancellationToken);
        if (!itemExists)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Food item was not found.");
        }

        var now = timeProvider.GetUtcNow();
        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        var review = await dbContext.Reviews
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(
                candidate => candidate.UserId == userId && candidate.FoodItemId == request.FoodItemId,
                cancellationToken);

        if (review is null)
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.UserId == userId, cancellationToken)
                ?? throw new ApiException(StatusCodes.Status404NotFound, "User was not found.");

            review = new Review
            {
                UserId = userId,
                FoodItemId = request.FoodItemId,
                Rating = request.Rating,
                Comment = comment,
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.Reviews.Add(review);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new ReviewResponse(
                review.ReviewId,
                review.UserId,
                user.FullName,
                review.FoodItemId,
                review.Rating,
                review.Comment,
                review.CreatedAt,
                review.UpdatedAt);
        }

        review.Rating = request.Rating;
        review.Comment = comment;
        review.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(review);
    }

    public async Task DeleteAsync(
        Guid actorUserId,
        int reviewId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var review = await dbContext.Reviews.SingleOrDefaultAsync(
            candidate => candidate.ReviewId == reviewId && (isAdmin || candidate.UserId == actorUserId),
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Review was not found.");

        dbContext.Reviews.Remove(review);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ReviewResponse Map(Review review) => new(
        review.ReviewId,
        review.UserId,
        review.User.FullName,
        review.FoodItemId,
        review.Rating,
        review.Comment,
        review.CreatedAt,
        review.UpdatedAt);
}
