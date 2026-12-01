using SmartCanteen.API.DTOs.Reviews;

namespace SmartCanteen.API.Interfaces;

public interface IReviewService
{
    Task<IReadOnlyList<FoodReviewSummaryResponse>> GetAllSummariesAsync(CancellationToken cancellationToken);
    Task<FoodReviewsDetailResponse> GetByFoodItemAsync(int foodItemId, CancellationToken cancellationToken);
    Task<ReviewResponse> UpsertAsync(Guid userId, UpsertReviewRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid actorUserId, int reviewId, bool isAdmin, CancellationToken cancellationToken);
}
