using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;

namespace asp.Controllers.Customer;

public class AccountController : ControllerBase
{
    private readonly AccountService _account = ServiceManager.Account;

    public record OpenAccountRequest(int CustomerId, string AccountType, int BranchId, decimal InitialBalance, decimal MinimumBalance);
    public async Task<IActionResult> Open(OpenAccountRequest req)
    {
        var result = await _account.OpenAccountAsync(req.CustomerId, req.AccountType, req.BranchId, req.InitialBalance, req.MinimumBalance);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record RequestOpenRequest(int CustomerId, string AccountType, decimal InitialDeposit);
    public async Task<IActionResult> RequestOpen(RequestOpenRequest req)
    {
        var result = await _account.RequestOpenAccountAsync(req.CustomerId, req.AccountType, req.InitialDeposit);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ListForCustomer(int customerId)
    {
        var accounts = await _account.ListCustomerAccountsAsync(customerId);
        return Ok(accounts);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _account.GetAccountDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Account not found.");
    }

    public async Task<IActionResult> Search(string accountNumber)
    {
        var account = await _account.SearchAccountByNumberAsync(accountNumber);
        return account != null ? Ok(account) : NotFound("Account not found.");
    }

    public async Task<IActionResult> GetBalance(int id)
    {
        var result = await _account.GetBalanceAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    public record StatusRequest(string Status);
    public async Task<IActionResult> SetStatus(int id, StatusRequest req)
    {
        var result = await _account.UpdateStatusAsync(id, req.Status);
        return result.Success ? Ok(result) : BadRequest(result);
    }


    public record MinimumBalanceRequest(decimal Amount);
    public async Task<IActionResult> SetMinimumBalance(int id, MinimumBalanceRequest req)
    {
        var result = await _account.SetMinimumBalanceAsync(id, req.Amount);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ValidateOwnership(int customerId, int id)
    {
        var owns = await _account.ValidateOwnershipAsync(customerId, id);
        return Ok(new { Owns = owns });
    }

    public async Task<IActionResult> CalculateInterest(int id)
    {
        var result = await _account.CalculateInterestAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
