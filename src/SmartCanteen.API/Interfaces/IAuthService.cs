using SmartCanteen.API.DTOs.Auth;

namespace SmartCanteen.API.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<UserResponse> GetProfileAsync(Guid userId, CancellationToken cancellationToken);
}
