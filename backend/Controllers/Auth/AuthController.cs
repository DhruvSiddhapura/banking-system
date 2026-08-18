using Microsoft.AspNetCore.Mvc;
using asp.Services.Auth;
using asp.Helpers;
using System.Security.Claims;

namespace asp.Controllers.Auth;

public class AuthController : ControllerBase
{
    private readonly AuthService _auth = ServiceManager.Auth;

    public record RegisterRequest(
        string Username, 
        string Email, 
        string Password,
        string FirstName,
        string LastName,
        string? Gender,
        DateTime DOB,
        string Phone,
        string CustomerType,
        string AccountType,
        decimal InitialDeposit,
        string Currency,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string State,
        string PostalCode,
        string Country,
        string AddressType,
        string PanNumber,
        string AadhaarNumber,
        string? DrivingLicenceNumber,
        string? PassportNumber
    );
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var result = await _auth.RegisterUserAsync(
            req.Username, 
            req.Email, 
            req.Password,
            req.FirstName,
            req.LastName,
            req.Gender,
            req.DOB,
            req.Phone,
            req.CustomerType,
            req.AccountType,
            req.InitialDeposit,
            req.Currency,
            req.AddressLine1,
            req.AddressLine2,
            req.City,
            req.State,
            req.PostalCode,
            req.Country,
            req.AddressType,
            req.PanNumber,
            req.AadhaarNumber,
            req.DrivingLicenceNumber,
            req.PassportNumber
        );
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record LinkRequest(int UserId, int CustomerId);
    public async Task<IActionResult> LinkCustomer(LinkRequest req)
    {
        var result = await _auth.LinkUserToCustomerAsync(req.UserId, req.CustomerId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record LoginRequest(string Username, string Password);
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var result = await _auth.LoginAsync(req.Username, req.Password);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    public record RefreshRequest(string RefreshToken);
    public async Task<IActionResult> Refresh(RefreshRequest req)
    {
        var result = await _auth.RefreshTokenAsync(req.RefreshToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record LogoutRequest(string RefreshToken);
    public async Task<IActionResult> Logout(LogoutRequest req)
    {
        var result = await _auth.LogoutAsync(req.RefreshToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record ChangePasswordRequest(string OldPassword, string NewPassword);
    public async Task<IActionResult> ChangePassword(ClaimsPrincipal user, ChangePasswordRequest req)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var result = await _auth.ChangePasswordAsync(userId, req.OldPassword, req.NewPassword);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record ForgotRequest(string Email);
    public async Task<IActionResult> ForgotPassword(ForgotRequest req)
    {
        var result = await _auth.ForgotPasswordAsync(req.Email);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record ResetRequest(string Token, string NewPassword);
    public async Task<IActionResult> ResetPassword(ResetRequest req)
    {
        var result = await _auth.ResetPasswordAsync(req.Token, req.NewPassword);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetCurrentUser(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var userDetails = await _auth.GetCurrentUserDetailsAsync(userId);
        return userDetails != null ? Ok(userDetails) : NotFound("User details not found.");
    }

    public async Task<IActionResult> CheckUsername(string username)
    {
        var available = await _auth.IsUsernameAvailableAsync(username);
        return Ok(new { Available = available });
    }

    public async Task<IActionResult> UnlockUser(int id)
    {
        var success = await _auth.UnlockUserAsync(id);
        return success ? Ok(new { Message = "User account successfully unlocked." }) : BadRequest("Failed to unlock user or user not found.");
    }
}
