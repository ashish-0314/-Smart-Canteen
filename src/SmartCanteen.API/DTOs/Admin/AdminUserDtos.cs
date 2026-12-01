using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Admin;

public sealed record AdminUserResponse(
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed class CreateStaffUserRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [StringLength(20)]
    public string? PhoneNumber { get; init; }

    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }

    [Required, StringLength(30)]
    public required string Role { get; init; }
}

public sealed class UpdateUserRoleRequest
{
    [Required, StringLength(30)]
    public required string Role { get; init; }
}

public sealed class UpdateUserStatusRequest
{
    public bool IsActive { get; init; }
}
