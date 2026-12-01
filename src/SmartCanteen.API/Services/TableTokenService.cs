using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SmartCanteen.API.Configuration;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class TableTokenService : ITableTokenService
{
    private const string TableSessionAudience = "SmartCanteen.TableSession";
    private const string ClaimTableId = "tid";
    private const string ClaimTableNumber = "tnum";
    private const string ClaimRotatedAt = "trot";

    private readonly string _pepper;
    private readonly byte[] _sessionSigningKey;
    private readonly string _issuer;
    private readonly int _sessionMinutes;
    private readonly TimeProvider _timeProvider;
    private readonly JwtSecurityTokenHandler _tokenHandler = new() { MapInboundClaims = false };

    public TableTokenService(
        IOptions<SecurityOptions> securityOptions,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider,
        ILogger<TableTokenService> logger)
    {
        _timeProvider = timeProvider;
        var jwt = jwtOptions.Value;
        var security = securityOptions.Value;
        _issuer = jwt.Issuer;
        _sessionMinutes = Math.Clamp(security.TableSessionMinutes, 15, 480);

        if (!string.IsNullOrWhiteSpace(security.QrTokenPepper))
        {
            if (security.QrTokenPepper.Length < 16)
            {
                throw new InvalidOperationException("Security:QrTokenPepper must be at least 16 characters when configured.");
            }
            _pepper = security.QrTokenPepper;
        }
        else
        {
            logger.LogWarning(
                "Security:QrTokenPepper is not configured; deriving an isolated key from Jwt:SigningKey. Configure an independent Security:QrTokenPepper in production.");
            _pepper = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"SmartCanteen.QrPepper.v1:{jwt.SigningKey}")));
        }

        _sessionSigningKey = SHA256.HashData(
            Encoding.UTF8.GetBytes($"SmartCanteen.TableSession.v1:{jwt.SigningKey}:{_pepper}"));
    }

    public string GenerateOpaqueToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public byte[] HashToken(string rawToken) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{_pepper}:{rawToken.Trim()}"));

    public bool VerifyTokenHash(string rawToken, byte[] expectedHash)
    {
        if (string.IsNullOrWhiteSpace(rawToken) || expectedHash.Length != 32)
        {
            return false;
        }

        var actualHash = HashToken(rawToken);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public (string Token, DateTimeOffset ExpiresAt) CreateTableSessionToken(CanteenTable table)
    {
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_sessionMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(_sessionSigningKey),
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTableId, table.TableId.ToString()),
            new Claim(ClaimTableNumber, table.TableNumber),
            new Claim(ClaimRotatedAt, table.QrRotatedAt.ToUnixTimeMilliseconds().ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: TableSessionAudience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (_tokenHandler.WriteToken(jwt), expiresAt);
    }

    public TableSessionClaim ValidateTableSessionToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw InvalidSession();
        }

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _issuer,
            ValidateAudience = true,
            ValidAudience = TableSessionAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(_sessionSigningKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        try
        {
            var principal = _tokenHandler.ValidateToken(token.Trim(), parameters, out var validatedToken);
            if (validatedToken is not JwtSecurityToken jwtToken
                || !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
            {
                throw InvalidSession();
            }

            var tableIdRaw = principal.FindFirstValue(ClaimTableId);
            var tableNumber = principal.FindFirstValue(ClaimTableNumber);
            var rotatedRaw = principal.FindFirstValue(ClaimRotatedAt);

            if (!int.TryParse(tableIdRaw, out var tableId)
                || string.IsNullOrWhiteSpace(tableNumber)
                || !long.TryParse(rotatedRaw, out var rotatedAtMs))
            {
                throw InvalidSession();
            }

            return new TableSessionClaim(tableId, tableNumber, rotatedAtMs);
        }
        catch (ApiException)
        {
            throw;
        }
        catch
        {
            throw InvalidSession();
        }
    }

    private static ApiException InvalidSession() => new(
        StatusCodes.Status401Unauthorized,
        "Your table QR session is invalid or expired.",
        "Please scan the QR code on your table again.");
}
