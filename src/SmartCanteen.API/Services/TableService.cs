using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Tables;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class TableService(
    ApplicationDbContext dbContext,
    ITableTokenService tokenService,
    TimeProvider timeProvider) : ITableService
{
    public async Task<IReadOnlyList<TableResponse>> GetAdminTablesAsync(CancellationToken cancellationToken)
    {
        var tables = await dbContext.CanteenTables
            .AsNoTracking()
            .OrderBy(table => table.TableNumber)
            .ToListAsync(cancellationToken);

        var activeCounts = await dbContext.Orders
            .AsNoTracking()
            .Where(order =>
                order.TableId != null
                && (order.OrderStatus == OrderStatuses.Pending
                    || order.OrderStatus == OrderStatuses.Accepted
                    || order.OrderStatus == OrderStatuses.Preparing
                    || order.OrderStatus == OrderStatuses.Ready))
            .GroupBy(order => order.TableId!.Value)
            .Select(group => new { TableId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.TableId, entry => entry.Count, cancellationToken);

        return tables
            .Select(table => Map(table, activeCounts.GetValueOrDefault(table.TableId)))
            .ToList();
    }

    public async Task<TableWithQrResponse> CreateTableAsync(
        TableRequest request,
        CancellationToken cancellationToken)
    {
        var tableNumber = NormalizeTableNumber(request.TableNumber);
        if (await dbContext.CanteenTables.AnyAsync(t => t.TableNumber == tableNumber, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status409Conflict, $"Table \"{tableNumber}\" already exists.");
        }

        var now = timeProvider.GetUtcNow();
        var rawToken = tokenService.GenerateOpaqueToken();
        var table = new CanteenTable
        {
            TableNumber = tableNumber,
            QrTokenHash = tokenService.HashToken(rawToken),
            Capacity = request.Capacity,
            IsActive = request.IsActive,
            QrRotatedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.CanteenTables.Add(table);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ApiException(StatusCodes.Status409Conflict, $"Table \"{tableNumber}\" already exists.");
        }

        return new TableWithQrResponse(Map(table, 0), rawToken, $"/table/{rawToken}");
    }

    public async Task<TableResponse> UpdateTableAsync(
        int tableId,
        TableRequest request,
        CancellationToken cancellationToken)
    {
        var table = await dbContext.CanteenTables.SingleOrDefaultAsync(
            candidate => candidate.TableId == tableId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Table was not found.");

        var tableNumber = NormalizeTableNumber(request.TableNumber);
        var duplicate = await dbContext.CanteenTables.AnyAsync(
            candidate => candidate.TableId != tableId && candidate.TableNumber == tableNumber,
            cancellationToken);
        if (duplicate)
        {
            throw new ApiException(StatusCodes.Status409Conflict, $"Table \"{tableNumber}\" already exists.");
        }

        table.TableNumber = tableNumber;
        table.Capacity = request.Capacity;
        table.IsActive = request.IsActive;
        table.UpdatedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);
        var activeCount = await dbContext.Orders.CountAsync(
            order => order.TableId == tableId
                && (order.OrderStatus == OrderStatuses.Pending
                    || order.OrderStatus == OrderStatuses.Accepted
                    || order.OrderStatus == OrderStatuses.Preparing
                    || order.OrderStatus == OrderStatuses.Ready),
            cancellationToken);
        return Map(table, activeCount);
    }

    public async Task<TableWithQrResponse> RotateQrAsync(int tableId, CancellationToken cancellationToken)
    {
        var table = await dbContext.CanteenTables.SingleOrDefaultAsync(
            candidate => candidate.TableId == tableId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Table was not found.");

        var now = timeProvider.GetUtcNow();
        var rawToken = tokenService.GenerateOpaqueToken();
        table.QrTokenHash = tokenService.HashToken(rawToken);
        table.QrRotatedAt = now;
        table.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        var activeCount = await dbContext.Orders.CountAsync(
            order => order.TableId == tableId
                && (order.OrderStatus == OrderStatuses.Pending
                    || order.OrderStatus == OrderStatuses.Accepted
                    || order.OrderStatus == OrderStatuses.Preparing
                    || order.OrderStatus == OrderStatuses.Ready),
            cancellationToken);

        return new TableWithQrResponse(Map(table, activeCount), rawToken, $"/table/{rawToken}");
    }

    public async Task DeleteTableAsync(int tableId, CancellationToken cancellationToken)
    {
        var table = await dbContext.CanteenTables.SingleOrDefaultAsync(
            candidate => candidate.TableId == tableId,
            cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Table was not found.");

        if (await dbContext.Orders.AnyAsync(order => order.TableId == tableId, cancellationToken))
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "This table has existing order history and cannot be deleted.",
                "Deactivate the table instead to stop accepting new dine-in orders.");
        }

        dbContext.CanteenTables.Remove(table);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TableSessionResponse> ResolveQrAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            throw InvalidQr();
        }

        var tokenHash = tokenService.HashToken(rawToken);
        var table = await dbContext.CanteenTables
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.QrTokenHash == tokenHash, cancellationToken);

        if (table is null || !table.IsActive || !tokenService.VerifyTokenHash(rawToken, table.QrTokenHash))
        {
            throw InvalidQr();
        }

        var (sessionToken, expiresAt) = tokenService.CreateTableSessionToken(table);
        return new TableSessionResponse(sessionToken, expiresAt, table.TableNumber, table.Capacity);
    }

    private static string NormalizeTableNumber(string value)
    {
        var trimmed = value.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Table number is required.");
        }
        return trimmed;
    }

    private static ApiException InvalidQr() => new(
        StatusCodes.Status404NotFound,
        "This table QR code is invalid or no longer active.",
        "Ask canteen staff for an updated table QR code.");

    private static TableResponse Map(CanteenTable table, int activeOrderCount) => new(
        table.TableId,
        table.TableNumber,
        table.Capacity,
        table.IsActive,
        table.QrRotatedAt,
        table.CreatedAt,
        table.UpdatedAt,
        activeOrderCount);
}
