using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Hubs;

[AllowAnonymous]
public sealed class OrderHub(
    ApplicationDbContext dbContext,
    ITableTokenService tableTokenService) : Hub
{
    public const string RoleKitchenGroup = "role:kitchen";
    public const string RoleStaffGroup = "role:staff";
    public const string RoleAdminGroup = "role:admin";

    public static string UserGroup(Guid userId) => $"user:{userId:D}";
    public static string OrderGroup(Guid orderId) => $"order:{orderId:D}";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.Identity?.IsAuthenticated == true)
        {
            var userIdRaw = Context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdRaw, out var userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
            }

            if (Context.User.IsInRole(AppRoles.Admin))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleAdminGroup);
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleKitchenGroup);
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleStaffGroup);
            }
            else if (Context.User.IsInRole(AppRoles.KitchenStaff))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleKitchenGroup);
            }
            else if (Context.User.IsInRole(AppRoles.CanteenStaff))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, RoleStaffGroup);
            }
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinGuestOrder(Guid orderId, string guestToken)
    {
        if (string.IsNullOrWhiteSpace(guestToken))
        {
            throw new HubException("A guest tracking token is required.");
        }

        var tokenHash = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.OrderId == orderId)
            .Select(order => order.GuestAccessTokenHash)
            .SingleOrDefaultAsync();

        if (tokenHash is null || !tableTokenService.VerifyTokenHash(guestToken, tokenHash))
        {
            throw new HubException("Unauthorized guest tracking token.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, OrderGroup(orderId));
    }
}
