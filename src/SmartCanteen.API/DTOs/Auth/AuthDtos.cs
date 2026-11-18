using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Auth;

public sealed class RegisterRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }

    [Phone, StringLength(20)]
    public string? PhoneNumber { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, StringLength(128)]
    public required string Password { get; init; }
}

public sealed record UserResponse(
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    DateTimeOffset CreatedAt);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserResponse User);
