using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Reviews;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Route("api/reviews")]
public sealed class ReviewsController(IReviewService reviewService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("summary")]
    public async Task<ActionResult<IReadOnlyList<FoodReviewSummaryResponse>>> Summaries(
        CancellationToken cancellationToken) =>
        Ok(await reviewService.GetAllSummariesAsync(cancellationToken));

    [AllowAnonymous]
    [HttpGet("food-items/{foodItemId:int}")]
    public async Task<ActionResult<FoodReviewsDetailResponse>> ByFoodItem(
        int foodItemId,
        CancellationToken cancellationToken) =>
        Ok(await reviewService.GetByFoodItemAsync(foodItemId, cancellationToken));

    [Authorize(Roles = AppRoles.Customer)]
    [HttpPost]
    public async Task<ActionResult<ReviewResponse>> Upsert(
        UpsertReviewRequest request,
        CancellationToken cancellationToken) =>
        Ok(await reviewService.UpsertAsync(GetUserId(), request, cancellationToken));

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin)]
    [HttpDelete("{reviewId:int}")]
    public async Task<IActionResult> Delete(int reviewId, CancellationToken cancellationToken)
    {
        await reviewService.DeleteAsync(GetUserId(), reviewId, User.IsInRole(AppRoles.Admin), cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "The access token is missing a valid user identifier.");
    }
}
