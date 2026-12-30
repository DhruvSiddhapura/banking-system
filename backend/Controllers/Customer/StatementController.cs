using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;
using System.Security.Claims;

namespace asp.Controllers.Customer;

public class StatementController : ControllerBase
{
    private readonly StatementService _statement = ServiceManager.Statement;

    public record StatementRequestModel(int AccountId, DateTime FromDate, DateTime ToDate, string Format);
    public async Task<IActionResult> RequestStatement(ClaimsPrincipal user, StatementRequestModel req)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = user.FindFirstValue(ClaimTypes.Role) ?? "Customer";

        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var result = await _statement.RequestStatementAsync(userId, role, req.AccountId, req.FromDate, req.ToDate, req.Format);
        return result.Success ? Ok(result.StatementData) : BadRequest(result);
    }

    public async Task<IActionResult> GetHistory(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = user.FindFirstValue(ClaimTypes.Role) ?? "Customer";

        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var history = await _statement.GetStatementHistoryAsync(userId, role);
        return Ok(history);
    }
}
