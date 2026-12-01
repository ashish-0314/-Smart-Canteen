using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Tables;

public sealed class TableRequest
{
    [Required, StringLength(30, MinimumLength = 1)]
    public required string TableNumber { get; init; }

    [Range(1, 30)]
    public int Capacity { get; init; } = 4;

    public bool IsActive { get; init; } = true;
}

public sealed record TableResponse(
    int TableId,
    string TableNumber,
    int Capacity,
    bool IsActive,
    DateTimeOffset QrRotatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int ActiveOrderCount);

public sealed record TableWithQrResponse(
    TableResponse Table,
    string QrToken,
    string QrPath);

public sealed class ResolveTableQrRequest
{
    [Required, StringLength(128, MinimumLength = 16)]
    public required string Token { get; init; }
}

public sealed record TableSessionResponse(
    string TableSessionToken,
    DateTimeOffset ExpiresAt,
    string TableNumber,
    int Capacity);
