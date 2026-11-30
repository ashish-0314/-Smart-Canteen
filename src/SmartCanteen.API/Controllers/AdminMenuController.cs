using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Menu;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[Route("api/admin/menu")]
public sealed class AdminMenuController(IMenuService menuService) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<MenuCategoryResponse>>> Categories(CancellationToken cancellationToken) =>
        Ok(await menuService.GetAdminCategoriesAsync(cancellationToken));

    [HttpPost("categories")]
    public async Task<ActionResult<MenuCategoryResponse>> CreateCategory(CategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await menuService.CreateCategoryAsync(request, cancellationToken);
        return Created($"/api/admin/menu/categories/{category.CategoryId}", category);
    }

    [HttpPut("categories/{categoryId:int}")]
    public async Task<ActionResult<MenuCategoryResponse>> UpdateCategory(int categoryId, CategoryRequest request, CancellationToken cancellationToken) =>
        Ok(await menuService.UpdateCategoryAsync(categoryId, request, cancellationToken));

    [HttpDelete("categories/{categoryId:int}")]
    public async Task<IActionResult> DeleteCategory(int categoryId, CancellationToken cancellationToken)
    {
        await menuService.DeleteCategoryAsync(categoryId, cancellationToken);
        return NoContent();
    }

    [HttpGet("items")]
    public async Task<ActionResult<IReadOnlyList<MenuItemResponse>>> Items(CancellationToken cancellationToken) =>
        Ok(await menuService.GetAdminItemsAsync(cancellationToken));

    [HttpPost("items")]
    public async Task<ActionResult<MenuItemResponse>> CreateItem(FoodItemRequest request, CancellationToken cancellationToken)
    {
        var item = await menuService.CreateFoodItemAsync(request, cancellationToken);
        return Created($"/api/admin/menu/items/{item.FoodItemId}", item);
    }

    [HttpPut("items/{foodItemId:int}")]
    public async Task<ActionResult<MenuItemResponse>> UpdateItem(int foodItemId, FoodItemRequest request, CancellationToken cancellationToken) =>
        Ok(await menuService.UpdateFoodItemAsync(foodItemId, request, cancellationToken));

    [HttpPatch("items/{foodItemId:int}/availability")]
    public async Task<ActionResult<MenuItemResponse>> SetAvailability(
        int foodItemId,
        AvailabilityRequest request,
        CancellationToken cancellationToken) =>
        Ok(await menuService.SetAvailabilityAsync(foodItemId, request.IsAvailable, cancellationToken));

    [HttpDelete("items/{foodItemId:int}")]
    public async Task<IActionResult> DeleteItem(int foodItemId, CancellationToken cancellationToken)
    {
        await menuService.DeleteFoodItemAsync(foodItemId, cancellationToken);
        return NoContent();
    }
}
