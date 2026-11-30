using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Menu;
using SmartCanteen.API.Interfaces;

namespace SmartCanteen.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/menu")]
public sealed class MenuController(IMenuService menuService) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<MenuCategoryResponse>>> Categories(CancellationToken cancellationToken) =>
        Ok(await menuService.GetPublicCategoriesAsync(cancellationToken));

    [HttpGet("items")]
    public async Task<ActionResult<IReadOnlyList<MenuItemResponse>>> Items(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] string? sort,
        CancellationToken cancellationToken) =>
        Ok(await menuService.GetPublicItemsAsync(search, categoryId, sort, cancellationToken));

    [HttpGet("items/{foodItemId:int}")]
    public async Task<ActionResult<MenuItemResponse>> Item(int foodItemId, CancellationToken cancellationToken) =>
        Ok(await menuService.GetPublicItemAsync(foodItemId, cancellationToken));
}
