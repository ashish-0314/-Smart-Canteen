using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Auth;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Services;

public sealed class AuthService(
    ApplicationDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ValidatePassword(request.Password);
        var normalizedEmail = NormalizeEmail(request.Email);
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
            Role = AppRoles.Customer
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

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalizedEmail,
            cancellationToken);

        if (user is null || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "This account is inactive.");
        }

        return BuildAuthResponse(user);
    }

    public async Task<UserResponse> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(
            candidate => candidate.UserId == userId && candidate.IsActive,
            cancellationToken);
        return user is null
            ? throw new ApiException(StatusCodes.Status404NotFound, "User was not found.")
            : MapUser(user);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var (token, expiresAt) = tokenService.CreateAccessToken(user);
        return new AuthResponse(token, expiresAt, MapUser(user));
    }

    private static UserResponse MapUser(User user) => new(
        user.UserId, user.FullName, user.Email, user.PhoneNumber, user.Role, user.CreatedAt);

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static void ValidatePassword(string password)
    {
        if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "Password does not meet the requirements.",
                "Use at least eight characters with an uppercase letter, a lowercase letter, and a number.");
        }
    }
}
