using Microsoft.AspNetCore.SignalR;

namespace Notification.Hubs;

public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.GetHttpContext()?.Request.Query["userId"];
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, userId!);
        }
        await base.OnConnectedAsync();
    }
}
