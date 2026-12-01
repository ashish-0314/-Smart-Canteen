using SmartCanteen.API.DTOs.Admin;

namespace SmartCanteen.API.Interfaces;

public interface IAdminUserService
{
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(string? role, string? search, CancellationToken cancellationToken);
    Task<AdminUserResponse> CreateUserAsync(CreateStaffUserRequest request, CancellationToken cancellationToken);
    Task<AdminUserResponse> UpdateRoleAsync(Guid actorUserId, Guid targetUserId, UpdateUserRoleRequest request, CancellationToken cancellationToken);
    Task<AdminUserResponse> UpdateStatusAsync(Guid actorUserId, Guid targetUserId, UpdateUserStatusRequest request, CancellationToken cancellationToken);
}
