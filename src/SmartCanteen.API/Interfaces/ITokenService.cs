using SmartCanteen.API.Models;

namespace SmartCanteen.API.Interfaces;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(User user);
}
