using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.DTOs.Admin;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Services;

public sealed class AdminAnalyticsService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IAdminAnalyticsService
{
    public async Task<AdminAnalyticsResponse> GetAnalyticsAsync(int days, CancellationToken cancellationToken)
    {
        var clampedDays = Math.Clamp(days, 7, 90);
        var todayUtc = timeProvider.GetUtcNow().UtcDateTime.Date;
        var windowStart = new DateTimeOffset(todayUtc.AddDays(-(clampedDays - 1)), TimeSpan.Zero);

        var roleCounts = await dbContext.Users
            .AsNoTracking()
            .GroupBy(user => user.Role)
            .Select(group => new { Role = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.Role, entry => entry.Count, cancellationToken);

        var totalCustomers = roleCounts.GetValueOrDefault(AppRoles.Customer);
        var totalStaff = roleCounts.GetValueOrDefault(AppRoles.Admin)
            + roleCounts.GetValueOrDefault(AppRoles.KitchenStaff)
            + roleCounts.GetValueOrDefault(AppRoles.CanteenStaff);

        var statusCounts = await dbContext.Orders
            .AsNoTracking()
            .GroupBy(order => order.OrderStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.Status, entry => entry.Count, cancellationToken);

        var pendingOrders = statusCounts.GetValueOrDefault(OrderStatuses.Pending);
        var activeOrders = pendingOrders
            + statusCounts.GetValueOrDefault(OrderStatuses.Accepted)
            + statusCounts.GetValueOrDefault(OrderStatuses.Preparing)
            + statusCounts.GetValueOrDefault(OrderStatuses.Ready);
        var completedOrders = statusCounts.GetValueOrDefault(OrderStatuses.Collected)
            + statusCounts.GetValueOrDefault(OrderStatuses.Served);
        var cancelledOrders = statusCounts.GetValueOrDefault(OrderStatuses.Cancelled);
        var totalOrders = statusCounts.Values.Sum();

        var totalRevenue = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.OrderStatus != OrderStatuses.Cancelled)
            .SumAsync(order => (decimal?)order.TotalAmount, cancellationToken) ?? 0m;

        var paidRevenue = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.PaymentStatus == PaymentStatuses.Paid)
            .SumAsync(order => (decimal?)order.TotalAmount, cancellationToken) ?? 0m;

        var nonCancelledCount = totalOrders - cancelledOrders;
        var averageOrderValue = nonCancelledCount > 0 ? Math.Round(totalRevenue / nonCancelledCount, 2) : 0m;

        var windowOrders = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.CreatedAt >= windowStart)
            .Select(order => new
            {
                order.CreatedAt,
                order.OrderStatus,
                order.PaymentStatus,
                order.TotalAmount
            })
            .ToListAsync(cancellationToken);

        var salesByDay = windowOrders
            .GroupBy(order => order.CreatedAt.UtcDateTime.Date)
            .ToDictionary(
                group => group.Key,
                group => new
                {
                    OrderCount = group.Count(),
                    Revenue = group.Where(o => o.OrderStatus != OrderStatuses.Cancelled).Sum(o => o.TotalAmount),
                    PaidRevenue = group.Where(o => o.PaymentStatus == PaymentStatuses.Paid).Sum(o => o.TotalAmount)
                });

        var dailySales = Enumerable.Range(0, clampedDays)
            .Select(offset =>
            {
                var date = todayUtc.AddDays(-(clampedDays - 1) + offset);
                var stats = salesByDay.GetValueOrDefault(date);
                return new DailySalesPoint(
                    date.ToString("yyyy-MM-dd"),
                    stats?.OrderCount ?? 0,
                    stats?.Revenue ?? 0m,
                    stats?.PaidRevenue ?? 0m);
            })
            .ToList();

        var typeBreakdownRaw = await dbContext.Orders
            .AsNoTracking()
            .GroupBy(order => order.OrderType)
            .Select(group => new
            {
                OrderType = group.Key,
                Count = group.Count(),
                Revenue = group.Sum(o => o.OrderStatus != OrderStatuses.Cancelled ? o.TotalAmount : 0m)
            })
            .ToListAsync(cancellationToken);

        var orderTypeBreakdown = new[] { OrderTypes.Takeaway, OrderTypes.PreOrder, OrderTypes.DineIn }
            .Select(type =>
            {
                var match = typeBreakdownRaw.FirstOrDefault(item => item.OrderType == type);
                return new OrderTypeStat(type, match?.Count ?? 0, match?.Revenue ?? 0m);
            })
            .ToList();

        var orderStatusBreakdown = new[]
        {
            OrderStatuses.Pending,
            OrderStatuses.Accepted,
            OrderStatuses.Preparing,
            OrderStatuses.Ready,
            OrderStatuses.Served,
            OrderStatuses.Collected,
            OrderStatuses.Cancelled
        }
            .Select(status => new OrderStatusStat(status, statusCounts.GetValueOrDefault(status)))
            .ToList();

        var popularItemsRaw = await dbContext.OrderItems
            .AsNoTracking()
            .Where(item => item.Order.OrderStatus != OrderStatuses.Cancelled)
            .GroupBy(item => new { item.FoodItemId, item.FoodItemName })
            .Select(group => new
            {
                group.Key.FoodItemId,
                group.Key.FoodItemName,
                TotalQuantity = group.Sum(item => item.Quantity),
                TotalRevenue = group.Sum(item => item.Subtotal),
                OrderCount = group.Count()
            })
            .OrderByDescending(item => item.TotalQuantity)
            .ThenByDescending(item => item.TotalRevenue)
            .Take(8)
            .ToListAsync(cancellationToken);

        var popularItems = popularItemsRaw
            .Select(item => new PopularItemStat(
                item.FoodItemId,
                item.FoodItemName,
                item.TotalQuantity,
                item.TotalRevenue,
                item.OrderCount))
            .ToList();

        var recentOrders = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.User)
            .OrderByDescending(order => order.CreatedAt)
            .Take(10)
            .Select(order => new RecentOrderStat(
                order.OrderId,
                order.OrderNumber,
                order.User != null ? order.User.FullName : (order.GuestName ?? "Guest"),
                order.OrderType,
                order.TableNumber,
                order.OrderStatus,
                order.PaymentStatus,
                order.TotalAmount,
                order.CreatedAt))
            .ToListAsync(cancellationToken);

        return new AdminAnalyticsResponse(
            clampedDays,
            totalCustomers,
            totalStaff,
            totalOrders,
            pendingOrders,
            activeOrders,
            completedOrders,
            cancelledOrders,
            totalRevenue,
            paidRevenue,
            averageOrderValue,
            dailySales,
            orderTypeBreakdown,
            orderStatusBreakdown,
            popularItems,
            recentOrders);
    }
}
