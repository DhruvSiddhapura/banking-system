using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;

namespace asp.Controllers.Customer;

public class LoanController : ControllerBase
{
    private readonly LoanService _loan = ServiceManager.Loan;

    public record ApplyLoanRequest(int CustomerId, int BranchId, decimal LoanAmount, decimal InterestRate, int TenureMonths, int DisbursementAccountId);
    public async Task<IActionResult> Apply(ApplyLoanRequest req)
    {
        var result = await _loan.ApplyLoanAsync(req.CustomerId, req.BranchId, req.LoanAmount, req.InterestRate, req.TenureMonths, req.DisbursementAccountId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> Approve(int id)
    {
        var result = await _loan.ApproveLoanAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record RejectRequest(string Reason);
    public async Task<IActionResult> Reject(int id, RejectRequest req)
    {
        var result = await _loan.RejectLoanAsync(id, req.Reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record PayEmiRequest(int AccountId, decimal Amount);
    public async Task<IActionResult> PayEmi(int id, PayEmiRequest req)
    {
        var result = await _loan.PayEmiAsync(id, req.AccountId, req.Amount);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _loan.GetLoanDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Loan not found.");
    }

    public async Task<IActionResult> GetHistory(int customerId)
    {
        var history = await _loan.ListLoanHistoryAsync(customerId);
        return Ok(history);
    }

    public async Task<IActionResult> GetSchedule(int id)
    {
        var schedule = await _loan.GetEmiScheduleAsync(id);
        return Ok(schedule);
    }
}
