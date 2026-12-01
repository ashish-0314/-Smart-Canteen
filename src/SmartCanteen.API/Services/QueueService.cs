using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Queue;
using SmartCanteen.API.Exceptions;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class QueueService(ApplicationDbContext dbContext) : IQueueService
{
    private const double KitchenParallelism = 2.0;

    public async Task<QueueEntry> CreateEntryInTransactionAsync(Order order, CancellationToken cancellationToken)
    {
        var sequenceNumber = await AllocateSequenceNumberAsync(cancellationToken);
        var entry = new QueueEntry
        {
            OrderId = order.OrderId,
            SequenceNumber = sequenceNumber,
            QueueToken = $"Q-{sequenceNumber:D3}",
            QueueStatus = QueueStatuses.Waiting,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt
        };
        dbContext.QueueEntries.Add(entry);
        return entry;
    }

    public async Task<IReadOnlyList<QueuePositionResponse>> GetMyQueuePositionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var myEntries = await dbContext.QueueEntries
            .AsNoTracking()
            .Include(entry => entry.Order)
                .ThenInclude(order => order.Items)
            .Where(entry =>
                entry.Order.UserId == userId
                && (entry.QueueStatus == QueueStatuses.Waiting
                    || entry.QueueStatus == QueueStatuses.InProgress
                    || entry.QueueStatus == QueueStatuses.Ready))
            .OrderBy(entry => entry.SequenceNumber)
            .ToListAsync(cancellationToken);

        if (myEntries.Count == 0)
        {
            return [];
        }

        var activeQueue = await LoadActiveWaitingSnapshotsAsync(cancellationToken);
        return myEntries
            .Select(entry => BuildPosition(entry, activeQueue, includeCustomerName: false))
            .ToList();
    }

    public async Task<QueuePositionResponse> GetOrderQueuePositionAsync(
        Guid userId,
        Guid orderId,
        bool canReadAny,
        CancellationToken cancellationToken)
    {
        var entry = await dbContext.QueueEntries
            .AsNoTracking()
            .Include(candidate => candidate.Order)
                .ThenInclude(order => order.Items)
            .Include(candidate => candidate.Order)
                .ThenInclude(order => order.User)
            .SingleOrDefaultAsync(
                candidate => candidate.OrderId == orderId && (canReadAny || candidate.Order.UserId == userId),
                cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Queue entry was not found for this order.");

        var activeQueue = await LoadActiveWaitingSnapshotsAsync(cancellationToken);
        return BuildPosition(entry, activeQueue, includeCustomerName: canReadAny);
    }

    public async Task<IReadOnlyList<QueuePositionResponse>> GetActiveQueueAsync(CancellationToken cancellationToken)
    {
        var entries = await dbContext.QueueEntries
            .AsNoTracking()
            .Include(entry => entry.Order)
                .ThenInclude(order => order.Items)
            .Include(entry => entry.Order)
                .ThenInclude(order => order.User)
            .Where(entry =>
                entry.QueueStatus == QueueStatuses.Waiting
                || entry.QueueStatus == QueueStatuses.InProgress
                || entry.QueueStatus == QueueStatuses.Ready)
            .OrderBy(entry => entry.SequenceNumber)
            .Take(100)
            .ToListAsync(cancellationToken);

        var activeQueue = entries
            .Where(entry => entry.QueueStatus == QueueStatuses.Waiting || entry.QueueStatus == QueueStatuses.InProgress)
            .Select(entry => new ActiveQueueSnapshot(
                entry.SequenceNumber,
                entry.Order.Items.Count > 0 ? entry.Order.Items.Max(item => item.PreparationTimeMinutes) : 5))
            .ToList();

        return entries
            .Select(entry => BuildPosition(entry, activeQueue, includeCustomerName: true))
            .ToList();
    }

    private async Task<long> AllocateSequenceNumberAsync(CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM [canteen].[QueueSequence] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = 1)
            BEGIN
                INSERT INTO [canteen].[QueueSequence] ([Id], [NextValue]) VALUES (1, 1);
            END
            UPDATE [canteen].[QueueSequence] WITH (UPDLOCK, HOLDLOCK)
            SET [NextValue] = [NextValue] + 1
            OUTPUT DELETED.[NextValue]
            WHERE [Id] = 1;
            """;

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(result);
    }

    private async Task<List<ActiveQueueSnapshot>> LoadActiveWaitingSnapshotsAsync(CancellationToken cancellationToken)
    {
        var activeEntries = await dbContext.QueueEntries
            .AsNoTracking()
            .Where(entry =>
                entry.QueueStatus == QueueStatuses.Waiting
                || entry.QueueStatus == QueueStatuses.InProgress)
            .OrderBy(entry => entry.SequenceNumber)
            .Select(entry => new
            {
                entry.SequenceNumber,
                MaxPrep = entry.Order.Items.Select(item => (int?)item.PreparationTimeMinutes).Max() ?? 5
            })
            .ToListAsync(cancellationToken);

        return activeEntries
            .Select(item => new ActiveQueueSnapshot(item.SequenceNumber, item.MaxPrep))
            .ToList();
    }

    private static QueuePositionResponse BuildPosition(
        QueueEntry entry,
        List<ActiveQueueSnapshot> activeQueue,
        bool includeCustomerName)
    {
        int? position = null;
        int? ordersAhead = null;
        int? estimatedWaitMinutes = null;

        if (entry.QueueStatus == QueueStatuses.Ready)
        {
            position = 0;
            ordersAhead = 0;
            estimatedWaitMinutes = 0;
        }
        else if (entry.QueueStatus == QueueStatuses.Waiting || entry.QueueStatus == QueueStatuses.InProgress)
        {
            var ahead = activeQueue.Where(candidate => candidate.SequenceNumber < entry.SequenceNumber).ToList();
            ordersAhead = ahead.Count;
            position = ahead.Count + 1;

            var ownPrep = entry.Order.Items.Count > 0
                ? entry.Order.Items.Max(item => item.PreparationTimeMinutes)
                : 5;
            var workAheadMinutes = ahead.Sum(item => item.MaxPreparationMinutes);
            estimatedWaitMinutes = Math.Clamp(
                (int)Math.Ceiling((workAheadMinutes / KitchenParallelism) + ownPrep),
                ownPrep,
                180);
        }

        return new QueuePositionResponse(
            entry.OrderId,
            entry.Order.OrderNumber,
            entry.Order.OrderType,
            entry.Order.OrderStatus,
            entry.QueueToken,
            entry.SequenceNumber,
            entry.QueueStatus,
            position,
            ordersAhead,
            estimatedWaitMinutes,
            entry.Order.EstimatedReadyAt,
            entry.CreatedAt,
            includeCustomerName ? (entry.Order.User?.FullName ?? entry.Order.GuestName ?? "Customer") : null);
    }

    private sealed record ActiveQueueSnapshot(long SequenceNumber, int MaxPreparationMinutes);
}
