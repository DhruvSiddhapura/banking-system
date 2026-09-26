using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;

namespace asp.Controllers.Customer;

public class FDController : ControllerBase
{
    private readonly FDService _fd = ServiceManager.FD;

    public record CreateFDRequest(int CustomerId, int FundingAccountId, int BranchId, decimal PrincipalAmount, decimal InterestRate, int TenureMonths, bool AutoRenewal);
    public async Task<IActionResult> Create(CreateFDRequest req)
    {
        var result = await _fd.CreateFDAsync(req.CustomerId, req.FundingAccountId, req.BranchId, req.PrincipalAmount, req.InterestRate, req.TenureMonths, req.AutoRenewal);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _fd.GetFDDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Fixed Deposit not found.");
    }

    public async Task<IActionResult> Close(int id)
    {
        var result = await _fd.CloseFDAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> Settle(int id)
    {
        var result = await _fd.CloseFDAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> Renew(int id)
    {
        var result = await _fd.RenewFDAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ListForCustomer(int customerId)
    {
        var fds = await _fd.ListCustomerFDsAsync(customerId);
        return Ok(fds);
    }

    public async Task<IActionResult> ToggleAutoRenewal(int id)
    {
        var result = await _fd.ToggleAutoRenewalAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
