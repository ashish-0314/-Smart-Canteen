using SmartCanteen.API.DTOs.Menu;

namespace SmartCanteen.API.Interfaces;

public interface IMenuService
{
    Task<IReadOnlyList<MenuCategoryResponse>> GetPublicCategoriesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<MenuItemResponse>> GetPublicItemsAsync(string? search, int? categoryId, string? sort, CancellationToken cancellationToken);
    Task<MenuItemResponse> GetPublicItemAsync(int foodItemId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MenuCategoryResponse>> GetAdminCategoriesAsync(CancellationToken cancellationToken);
    Task<MenuCategoryResponse> CreateCategoryAsync(CategoryRequest request, CancellationToken cancellationToken);
    Task<MenuCategoryResponse> UpdateCategoryAsync(int categoryId, CategoryRequest request, CancellationToken cancellationToken);
    Task DeleteCategoryAsync(int categoryId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MenuItemResponse>> GetAdminItemsAsync(CancellationToken cancellationToken);
    Task<MenuItemResponse> CreateFoodItemAsync(FoodItemRequest request, CancellationToken cancellationToken);
    Task<MenuItemResponse> UpdateFoodItemAsync(int foodItemId, FoodItemRequest request, CancellationToken cancellationToken);
    Task<MenuItemResponse> SetAvailabilityAsync(int foodItemId, bool isAvailable, CancellationToken cancellationToken);
    Task DeleteFoodItemAsync(int foodItemId, CancellationToken cancellationToken);
}
