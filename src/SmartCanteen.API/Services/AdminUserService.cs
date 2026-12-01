using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Admin;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Services;

public sealed class AdminUserService(
    ApplicationDbContext dbContext,
    IPasswordHasher<User> passwordHasher) : IAdminUserService
{
    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(
        string? role,
        string? search,
        CancellationToken cancellationToken)
    {
        IQueryable<User> query = dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalizedRole = NormalizeRole(role);
            query = query.Where(user => user.Role == normalizedRole);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user =>
                user.FullName.Contains(term)
                || user.Email.Contains(term)
                || (user.PhoneNumber != null && user.PhoneNumber.Contains(term)));
        }

        return (await query
            .OrderByDescending(user => user.CreatedAt)
            .Take(200)
            .ToListAsync(cancellationToken))
            .Select(Map)
            .ToList();
    }

    public async Task<AdminUserResponse> CreateUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken)
    {
        ValidatePassword(request.Password);
        var role = NormalizeRole(request.Role);
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        if (await dbContext.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "Email is already registered.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = string.Empty,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            Role = role,
            IsActive = true
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "Email is already registered.");
        }

        return Map(user);
    }

    public async Task<AdminUserResponse> UpdateRoleAsync(
        Guid actorUserId,
        Guid targetUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (actorUserId == targetUserId)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "You cannot change your own role.",
                "Use another administrator account to modify this role.");
        }

        var role = NormalizeRole(request.Role);
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.UserId == targetUserId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "User was not found.");

        user.Role = role;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    public async Task<AdminUserResponse> UpdateStatusAsync(
        Guid actorUserId,
        Guid targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (actorUserId == targetUserId && !request.IsActive)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "You cannot deactivate your own administrator account.");
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.UserId == targetUserId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "User was not found.");

        user.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(user);
    }

    private static string NormalizeRole(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Equals(AppRoles.Customer, StringComparison.OrdinalIgnoreCase)) return AppRoles.Customer;
        if (trimmed.Equals(AppRoles.KitchenStaff, StringComparison.OrdinalIgnoreCase)) return AppRoles.KitchenStaff;
        if (trimmed.Equals(AppRoles.CanteenStaff, StringComparison.OrdinalIgnoreCase)) return AppRoles.CanteenStaff;
        if (trimmed.Equals(AppRoles.Admin, StringComparison.OrdinalIgnoreCase)) return AppRoles.Admin;
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Role must be Customer, KitchenStaff, CanteenStaff, or Admin.");
    }

    private static void ValidatePassword(string password)
    {
        if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Password does not meet the requirements.",
                "Use at least eight characters with an uppercase letter, a lowercase letter, and a number.");
        }
    }

    private static AdminUserResponse Map(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role,
        user.IsActive,
        user.CreatedAt);
}
