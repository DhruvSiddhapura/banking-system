using Microsoft.AspNetCore.Mvc;
using asp.Services.Admin;
using asp.Helpers;

namespace asp.Controllers.Admin;

public class AdminController : ControllerBase
{
    private readonly AdminService _admin = ServiceManager.Admin;

    public async Task<IActionResult> GetStatistics()
    {
        var stats = await _admin.GetStatisticsAsync();
        return Ok(stats);
    }

    public async Task<IActionResult> GetDashboard()
    {
        var summary = await _admin.GetAdminDashboardDataAsync();
        return Ok(summary);
    }

    public async Task<IActionResult> GetRequests()
    {
        var list = await _admin.GetPendingRequestsAsync();
        return Ok(list);
    }

    public async Task<IActionResult> Approve(string id)
    {
        var result = await _admin.ApproveRequestAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record RejectRequest(string Reason);
    public async Task<IActionResult> Reject(string id, RejectRequest req)
    {
        var result = await _admin.RejectRequestAsync(id, req.Reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetEntitySummary(string entity)
    {
        var summary = await _admin.GetEntitySummaryAsync(entity);
        return Ok(summary);
    }

    public async Task<IActionResult> ListAccounts(string? status, string? type, string? search)
    {
        var list = await _admin.ListAllAccountsAsync(status, type, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListCards(string? status, string? search)
    {
        var list = await _admin.ListAllCardsAsync(status, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListLoans(string? status, string? search)
    {
        var list = await _admin.ListAllLoansAsync(status, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListFDs(string? status, string? search)
    {
        var list = await _admin.ListAllFDsAsync(status, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListTransactions(string? type, string? status, string? search)
    {
        var list = await _admin.ListAllTransactionsAsync(type, status, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListUsers(string? role, string? search)
    {
        var list = await _admin.ListAllUsersAsync(role, search);
        return Ok(list);
    }

    public async Task<IActionResult> ListBeneficiaries(string? search)
    {
        var list = await _admin.ListAllBeneficiariesAsync(search);
        return Ok(list);
    }

    public async Task<IActionResult> CloseLoan(int id)
    {
        var result = await _admin.CloseLoanAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ApproveKyc(int id)
    {
        var result = await _admin.ApproveKycAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record RejectAppRequest(string Reason);
    public async Task<IActionResult> RejectKyc(int id, RejectAppRequest req)
    {
        var result = await _admin.RejectKycAsync(id, req.Reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ApproveAccount(int id)
    {
        var result = await _admin.ApproveAccountAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> RejectAccount(int id, RejectAppRequest req)
    {
        var result = await _admin.RejectAccountAsync(id, req.Reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
