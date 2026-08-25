using Microsoft.AspNetCore.Mvc;
using asp.Services.Admin;
using asp.Helpers;

namespace asp.Controllers.Admin;

public class AuditController : ControllerBase
{
    private readonly AuditService _audit = ServiceManager.Audit;

    public async Task<IActionResult> GetLogs(
        int? userId, 
        string? module, 
        DateTime? fromDate, 
        DateTime? toDate, 
        string? search, 
        string? action, 
        string? performedBy, 
        string? status)
    {
        var logs = await _audit.GetAuditLogsAsync(userId, module, fromDate, toDate, search, action, performedBy, status);
        return Ok(logs);
    }

    public async Task<IActionResult> GetOverviewStats()
    {
        var stats = await _audit.GetAuditOverviewStatsAsync();
        return Ok(stats);
    }
}
