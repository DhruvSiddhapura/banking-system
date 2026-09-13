using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;
using Microsoft.Data.SqlClient;

namespace asp.Controllers.Customer;

public class CardController : ControllerBase
{
    private readonly CardService _card = ServiceManager.Card;

    public record IssueCardRequest(int? AccountId, int? CustomerId, string CardHolderName, string Pin, string CardType, decimal? DailyLimit);
    public async Task<IActionResult> Issue(IssueCardRequest req)
    {
        var result = await _card.IssueCardAsync(req.AccountId, req.CustomerId, req.CardHolderName, req.Pin, req.CardType, req.DailyLimit);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record StatusRequest(string Status, string? BlockedBy = null);
    public async Task<IActionResult> UpdateStatus(int id, StatusRequest req)
    {
        var result = await _card.UpdateStatusAsync(id, req.Status, req.BlockedBy);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record PinRequest(string OldPin, string NewPin);
    public async Task<IActionResult> ChangePin(int id, PinRequest req)
    {
        var result = await _card.ChangePinAsync(id, req.OldPin, req.NewPin);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _card.GetCardDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Card not found.");
    }

    public async Task<IActionResult> ListForAccount(int accountId)
    {
        var cards = await _card.ListAccountCardsAsync(accountId);
        return Ok(cards);
    }

    public record PayBillRequest(int SourceAccountId, decimal Amount);
    public async Task<IActionResult> PayBill(int id, PayBillRequest req)
    {
        var result = await _card.PayBillAsync(id, req.SourceAccountId, req.Amount);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> PayFacilityBill(int id, PayBillRequest req)
    {
        var result = await _card.PayFacilityBillAsync(id, req.SourceAccountId, req.Amount);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record SimulatePurchaseRequest(string CardNumberMasked, string Pin, decimal Amount, string Merchant);
    public async Task<IActionResult> SimulatePurchase(SimulatePurchaseRequest req)
    {
        var result = await _card.SimulateCardPurchaseAsync(req.CardNumberMasked, req.Pin, req.Amount, req.Merchant);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record CardTransferRequest(string CardNumber, string ExpiryDate, string Cvv, string Pin, string ToAccountNumber, decimal Amount, string? Remarks);
    public async Task<IActionResult> CardTransfer(CardTransferRequest req)
    {
        var result = await _card.CardTransferAsync(req.CardNumber, req.ExpiryDate, req.Cvv, req.Pin, req.ToAccountNumber, req.Amount, req.Remarks);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record ApplyFacilityRequest(int CustomerId, decimal RequestedLimit, string Employment, decimal Income, string SourceOfIncome, string Purpose);
    public async Task<IActionResult> ApplyCreditFacility(ApplyFacilityRequest req)
    {
        var result = await _card.ApplyForCreditFacilityAsync(req.CustomerId, req.RequestedLimit, req.Employment, req.Income, req.SourceOfIncome, req.Purpose);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetCreditFacility(int customerId)
    {
        var facility = await _card.GetCreditFacilityAsync(customerId);
        return Ok(facility);
    }

    public async Task<IActionResult> ApplyCreditCard(int customerId)
    {
        var result = await _card.ApplyForCreditCardAsync(customerId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetPendingCreditCardApplication(int customerId)
    {
        var app = await _card.GetPendingCreditCardApplicationAsync(customerId);
        return Ok(app);
    }

    public async Task<IActionResult> ListForCustomer(int customerId)
    {
        var cards = await _card.ListCustomerCardsAsync(customerId);
        return Ok(cards);
    }

    public record RevealCardRequest(string PasswordConfirm);
    public async Task<IActionResult> RevealCard(int id, RevealCardRequest req)
    {
        using var conn = ServiceManager.Db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var pcmd = new SqlCommand(
            "SELECT u.PasswordHash FROM Users u " +
            "JOIN Customers c ON u.CustomerId = c.CustomerId " +
            "JOIN Accounts acc ON c.CustomerId = acc.CustomerId " +
            "JOIN Cards card ON acc.AccountId = card.AccountId " +
            "WHERE card.CardId = @CardId", conn);
        pcmd.Parameters.AddWithValue("@CardId", id);
        var hash = await pcmd.ExecuteScalarAsync() as string;

        if (hash == null) return BadRequest(new { Success = false, Message = "Card owner not found." });

        var revealed = await _card.RevealCardNumberAsync(id, req.PasswordConfirm, hash);
        return revealed != null ? Ok(new { Success = true, Data = revealed }) : BadRequest(new { Success = false, Message = "Invalid password validation." });
    }

    public async Task<IActionResult> ApplyLatePenalty(int id)
    {
        var result = await _card.ApplyLatePenaltyAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}

