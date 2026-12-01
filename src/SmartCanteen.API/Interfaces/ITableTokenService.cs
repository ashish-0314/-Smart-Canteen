using SmartCanteen.API.Models;

namespace SmartCanteen.API.Interfaces;

public sealed record TableSessionClaim(int TableId, string TableNumber, long RotatedAtUnixMs);

public interface ITableTokenService
{
    string GenerateOpaqueToken();
    byte[] HashToken(string rawToken);
    bool VerifyTokenHash(string rawToken, byte[] expectedHash);
    (string Token, DateTimeOffset ExpiresAt) CreateTableSessionToken(CanteenTable table);
    TableSessionClaim ValidateTableSessionToken(string token);
}
