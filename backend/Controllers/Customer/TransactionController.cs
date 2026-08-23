using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;

namespace asp.Controllers.Customer;

public class TransactionController : ControllerBase
{
    private readonly TransactionService _transaction = ServiceManager.Transaction;

    public record DepositRequest(int AccountId, decimal Amount, string? Remarks);
    public async Task<IActionResult> Deposit(DepositRequest req)
    {
        var result = await _transaction.DepositAsync(req.AccountId, req.Amount, req.Remarks);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record WithdrawRequest(int AccountId, decimal Amount, string? Remarks);
    public async Task<IActionResult> Withdraw(WithdrawRequest req)
    {
        var result = await _transaction.WithdrawAsync(req.AccountId, req.Amount, req.Remarks);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record TransferRequest(int FromAccountId, int ToAccountId, decimal Amount, string? Remarks);
    public async Task<IActionResult> Transfer(TransferRequest req)
    {
        var result = await _transaction.TransferAsync(req.FromAccountId, req.ToAccountId, req.Amount, req.Remarks);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _transaction.GetTransactionDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Transaction not found.");
    }

    public async Task<IActionResult> GetHistory(int accountId, string? type, DateTime? fromDate, DateTime? toDate)
    {
        var list = await _transaction.GetTransactionHistoryAsync(accountId, type, fromDate, toDate);
        return Ok(list);
    }

    public async Task<IActionResult> GetMiniStatement(int accountId)
    {
        var list = await _transaction.GetMiniStatementAsync(accountId);
        return Ok(list);
    }

    public async Task<IActionResult> Reverse(long id)
    {
        var result = await _transaction.ReverseTransactionAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
