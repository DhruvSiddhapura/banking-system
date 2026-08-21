using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;
using System.Security.Claims;

namespace asp.Controllers.Customer;

public class NotificationController : ControllerBase
{
    private readonly NotificationService _notification = ServiceManager.Notification;

    public async Task<IActionResult> GetNotifications(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var list = await _notification.GetUserNotificationsAsync(userId);
        return Ok(list);
    }

    public async Task<IActionResult> MarkAsRead(long id, ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var success = await _notification.MarkAsReadAsync(id, userId);
        return success ? Ok(new { Message = "Notification marked as read." }) : NotFound("Notification not found or unauthorized.");
    }

    public async Task<IActionResult> MarkAllAsRead(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var success = await _notification.MarkAllAsReadAsync(userId);
        return success ? Ok(new { Message = "All notifications marked as read." }) : BadRequest("Failed to mark notifications as read.");
    }

    public async Task<IActionResult> Delete(long id, ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var success = await _notification.DeleteNotificationAsync(id, userId);
        return success ? Ok(new { Message = "Notification deleted." }) : NotFound("Notification not found or unauthorized.");
    }

    public async Task<IActionResult> ClearAll(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var success = await _notification.DeleteAllNotificationsAsync(userId);
        return success ? Ok(new { Message = "All notifications cleared." }) : BadRequest("Failed to clear notifications.");
    }
}
