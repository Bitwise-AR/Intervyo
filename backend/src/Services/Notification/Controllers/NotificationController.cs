using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Notification.Hubs;

namespace Notification.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationController : ControllerBase
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationController(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationRequest request)
    {
        if (string.IsNullOrEmpty(request.UserId))
        {
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", request.Message);
        }
        else
        {
            await _hubContext.Clients.Group(request.UserId).SendAsync("ReceiveNotification", request.Message);
        }
        return Ok(new { success = true });
    }
}

public class SendNotificationRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
