using Microsoft.AspNetCore.Mvc;
using asp.Services.Customer;
using asp.Helpers;

namespace asp.Controllers.Customer;

public class BeneficiaryController : ControllerBase
{
    private readonly BeneficiaryService _beneficiary = ServiceManager.Beneficiary;

    public record AddBeneficiaryRequest(int CustomerId, string BeneficiaryAccountNumber, string? Nickname, string BeneficiaryType, string? BankName, string? IFSCCode);
    public async Task<IActionResult> Add(AddBeneficiaryRequest req)
    {
        var result = await _beneficiary.AddBeneficiaryAsync(req.CustomerId, req.BeneficiaryAccountNumber, req.Nickname, req.BeneficiaryType, req.BankName, req.IFSCCode);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> Remove(int id, int customerId)
    {
        var result = await _beneficiary.RemoveBeneficiaryAsync(customerId, id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> ListForCustomer(int customerId)
    {
        var list = await _beneficiary.ListBeneficiariesAsync(customerId);
        return Ok(list);
    }

    public record NicknameRequest(int CustomerId, string Nickname);
    public async Task<IActionResult> UpdateNickname(int id, NicknameRequest req)
    {
        var result = await _beneficiary.UpdateNicknameAsync(req.CustomerId, id, req.Nickname);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record StatusRequest(int CustomerId, bool IsActive);
    public async Task<IActionResult> UpdateStatus(int id, StatusRequest req)
    {
        var result = await _beneficiary.UpdateStatusAsync(req.CustomerId, id, req.IsActive);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
