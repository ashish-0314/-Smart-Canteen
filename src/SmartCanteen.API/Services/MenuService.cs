using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Menu;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class MenuService(ApplicationDbContext dbContext, TimeProvider timeProvider) : IMenuService
{
    public async Task<IReadOnlyList<MenuCategoryResponse>> GetPublicCategoriesAsync(CancellationToken cancellationToken) =>
        await dbContext.Categories.AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.CategoryName)
            .Select(category => new MenuCategoryResponse(
                category.CategoryId, category.CategoryName, category.Description, category.IsActive,
                category.FoodItems.Count(item => item.IsActive && item.IsAvailable),
                category.CreatedAt, category.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MenuItemResponse>> GetPublicItemsAsync(
        string? search,
        int? categoryId,
        string? sort,
        CancellationToken cancellationToken)
    {
        var query = dbContext.FoodItems.AsNoTracking()
            .Where(item => item.IsActive && item.IsAvailable && item.Category.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (term.Length > 100)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "Search text is too long.");
            }

            query = query.Where(item => item.Name.Contains(term) || (item.Description != null && item.Description.Contains(term)));
        }

        if (categoryId is > 0)
        {
            query = query.Where(item => item.CategoryId == categoryId.Value);
        }

        query = sort?.Trim().ToLowerInvariant() switch
        {
            "price-asc" => query.OrderBy(item => item.Price).ThenBy(item => item.Name),
            "price-desc" => query.OrderByDescending(item => item.Price).ThenBy(item => item.Name),
            "prep" => query.OrderBy(item => item.PreparationTimeMinutes).ThenBy(item => item.Name),
            null or "" or "name" => query.OrderBy(item => item.Name),
            _ => throw new ApiException(StatusCodes.Status400BadRequest, "Unsupported menu sort option.")
        };

        return await query.Select(item => new MenuItemResponse(
            item.FoodItemId, item.CategoryId, item.Category.CategoryName, item.Name, item.Description,
            item.Price, item.ImageUrl, item.PreparationTimeMinutes, item.IsAvailable, item.IsActive,
            item.CreatedAt, item.UpdatedAt)).ToListAsync(cancellationToken);
    }

    public async Task<MenuItemResponse> GetPublicItemAsync(int foodItemId, CancellationToken cancellationToken)
    {
        var item = await dbContext.FoodItems.AsNoTracking()
            .Where(candidate => candidate.FoodItemId == foodItemId && candidate.IsActive && candidate.IsAvailable && candidate.Category.IsActive)
            .Select(item => new MenuItemResponse(
                item.FoodItemId, item.CategoryId, item.Category.CategoryName, item.Name, item.Description,
                item.Price, item.ImageUrl, item.PreparationTimeMinutes, item.IsAvailable, item.IsActive,
                item.CreatedAt, item.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);
        return item ?? throw new ApiException(StatusCodes.Status404NotFound, "Food item was not found.");
    }

    public async Task<IReadOnlyList<MenuCategoryResponse>> GetAdminCategoriesAsync(CancellationToken cancellationToken) =>
        await dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.CategoryName)
            .Select(category => new MenuCategoryResponse(
                category.CategoryId, category.CategoryName, category.Description, category.IsActive,
                category.FoodItems.Count, category.CreatedAt, category.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<MenuCategoryResponse> CreateCategoryAsync(CategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.CategoryName.Trim();
        ValidateTrimmedName(name, "Category", 80);
        await EnsureCategoryNameIsUniqueAsync(name, null, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var category = new Category
        {
            CategoryName = name,
            Description = Clean(request.Description),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Categories.Add(category);
        await SaveChangesAsync("A category with this name already exists.", cancellationToken);
        return MapCategory(category, 0);
    }

    public async Task<MenuCategoryResponse> UpdateCategoryAsync(int categoryId, CategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await GetCategoryAsync(categoryId, cancellationToken);
        var name = request.CategoryName.Trim();
        ValidateTrimmedName(name, "Category", 80);
        await EnsureCategoryNameIsUniqueAsync(name, categoryId, cancellationToken);
        category.CategoryName = name;
        category.Description = Clean(request.Description);
        category.IsActive = request.IsActive;
        category.UpdatedAt = timeProvider.GetUtcNow();
        await SaveChangesAsync("A category with this name already exists.", cancellationToken);
        var count = await dbContext.FoodItems.CountAsync(item => item.CategoryId == categoryId, cancellationToken);
        return MapCategory(category, count);
    }

    public async Task DeleteCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await GetCategoryAsync(categoryId, cancellationToken);
        if (await dbContext.FoodItems.AnyAsync(item => item.CategoryId == categoryId, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "This category still contains food items.", "Move or delete its food items before deleting the category.");
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MenuItemResponse>> GetAdminItemsAsync(CancellationToken cancellationToken) =>
        await dbContext.FoodItems.AsNoTracking()
            .OrderBy(item => item.Category.CategoryName)
            .ThenBy(item => item.Name)
            .Select(item => new MenuItemResponse(
                item.FoodItemId, item.CategoryId, item.Category.CategoryName, item.Name, item.Description,
                item.Price, item.ImageUrl, item.PreparationTimeMinutes, item.IsAvailable, item.IsActive,
                item.CreatedAt, item.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<MenuItemResponse> CreateFoodItemAsync(FoodItemRequest request, CancellationToken cancellationToken)
    {
        await EnsureActiveCategoryAsync(request.CategoryId, cancellationToken);
        ValidateImageUrl(request.ImageUrl);
        var name = request.Name.Trim();
        ValidateTrimmedName(name, "Food item", 120);
        var now = timeProvider.GetUtcNow();
        var item = new FoodItem
        {
            CategoryId = request.CategoryId,
            Name = name,
            Description = Clean(request.Description),
            Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero),
            ImageUrl = Clean(request.ImageUrl),
            PreparationTimeMinutes = request.PreparationTimeMinutes,
            IsAvailable = request.IsAvailable,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.FoodItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(item).Reference(candidate => candidate.Category).LoadAsync(cancellationToken);
        return MapItem(item);
    }

    public async Task<MenuItemResponse> UpdateFoodItemAsync(int foodItemId, FoodItemRequest request, CancellationToken cancellationToken)
    {
        var item = await GetFoodItemAsync(foodItemId, cancellationToken);
        await EnsureActiveCategoryAsync(request.CategoryId, cancellationToken);
        ValidateImageUrl(request.ImageUrl);
        var name = request.Name.Trim();
        ValidateTrimmedName(name, "Food item", 120);
        item.CategoryId = request.CategoryId;
        item.Name = name;
        item.Description = Clean(request.Description);
        item.Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero);
        item.ImageUrl = Clean(request.ImageUrl);
        item.PreparationTimeMinutes = request.PreparationTimeMinutes;
        item.IsAvailable = request.IsAvailable;
        item.IsActive = request.IsActive;
        item.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(item).Reference(candidate => candidate.Category).LoadAsync(cancellationToken);
        return MapItem(item);
    }

    public async Task<MenuItemResponse> SetAvailabilityAsync(int foodItemId, bool isAvailable, CancellationToken cancellationToken)
    {
        var item = await GetFoodItemAsync(foodItemId, cancellationToken);
        item.IsAvailable = isAvailable;
        item.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(item).Reference(candidate => candidate.Category).LoadAsync(cancellationToken);
        return MapItem(item);
    }

    public async Task DeleteFoodItemAsync(int foodItemId, CancellationToken cancellationToken)
    {
        var item = await GetFoodItemAsync(foodItemId, cancellationToken);
        dbContext.FoodItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> GetCategoryAsync(int categoryId, CancellationToken cancellationToken) =>
        await dbContext.Categories.SingleOrDefaultAsync(category => category.CategoryId == categoryId, cancellationToken)
        ?? throw new ApiException(StatusCodes.Status404NotFound, "Category was not found.");

    private async Task<FoodItem> GetFoodItemAsync(int foodItemId, CancellationToken cancellationToken) =>
        await dbContext.FoodItems.SingleOrDefaultAsync(item => item.FoodItemId == foodItemId, cancellationToken)
        ?? throw new ApiException(StatusCodes.Status404NotFound, "Food item was not found.");

    private async Task EnsureActiveCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Categories.AnyAsync(category => category.CategoryId == categoryId && category.IsActive, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Select an active category.");
        }
    }

    private async Task EnsureCategoryNameIsUniqueAsync(string name, int? excludedId, CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(
            category => category.CategoryName == name && (!excludedId.HasValue || category.CategoryId != excludedId.Value),
            cancellationToken))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "A category with this name already exists.");
        }
    }

    private async Task SaveChangesAsync(string conflictMessage, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ApiException(StatusCodes.Status409Conflict, conflictMessage);
        }
    }

    private static void ValidateImageUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Image URL must use HTTP or HTTPS.");
        }
    }

    private static void ValidateTrimmedName(string value, string label, int maximumLength)
    {
        if (value.Length < 2 || value.Length > maximumLength)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, $"{label} name must contain between 2 and {maximumLength} characters.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MenuCategoryResponse MapCategory(Category category, int foodItemCount) => new(
        category.CategoryId, category.CategoryName, category.Description, category.IsActive,
        foodItemCount, category.CreatedAt, category.UpdatedAt);

    private static MenuItemResponse MapItem(FoodItem item) => new(
        item.FoodItemId, item.CategoryId, item.Category.CategoryName, item.Name, item.Description,
        item.Price, item.ImageUrl, item.PreparationTimeMinutes, item.IsAvailable, item.IsActive,
        item.CreatedAt, item.UpdatedAt);
}
