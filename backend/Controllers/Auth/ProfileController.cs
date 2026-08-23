using Microsoft.AspNetCore.Mvc;
using asp.Services.Auth;
using asp.Helpers;
using System.Security.Claims;

namespace asp.Controllers.Auth;

public class ProfileController : ControllerBase
{
    private readonly ProfileService _profile = ServiceManager.Profile;

    public async Task<IActionResult> GetMyProfile(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var profile = await _profile.GetProfileAsync(userId);
        return profile != null ? Ok(profile) : NotFound("Profile not found.");
    }

    public record UpdateProfileRequest(string? ContactEmail, string? ContactPhone, string Theme, string? FirstName, string? LastName);
    public async Task<IActionResult> UpdateMyProfile(ClaimsPrincipal user, UpdateProfileRequest req)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var result = await _profile.UpdateProfileAsync(userId, req.ContactEmail, req.ContactPhone, req.Theme, req.FirstName, req.LastName);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record PhotoRequest(string PhotoUrl);
    public async Task<IActionResult> UploadPhoto(ClaimsPrincipal user, PhotoRequest req)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized("User ID not found in claims.");

        var result = await _profile.UploadProfilePictureAsync(userId, req.PhotoUrl);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
