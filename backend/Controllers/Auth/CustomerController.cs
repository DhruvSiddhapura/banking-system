using Microsoft.AspNetCore.Mvc;
using asp.Services.Guest;
using asp.Helpers;

namespace asp.Controllers.Guest;

public class CustomerController : ControllerBase
{
    private readonly CustomerService _customer = ServiceManager.Customer;

    public record CreateCustomerRequest(string FirstName, string LastName, string? Gender, DateTime DOB, string Email, string Phone, string CustomerType);
    public async Task<IActionResult> Create(CreateCustomerRequest req)
    {
        var result = await _customer.CreateCustomerAsync(req.FirstName, req.LastName, req.Gender, req.DOB, req.Email, req.Phone, req.CustomerType);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record UpdateCustomerRequest(string FirstName, string LastName, string? Gender, DateTime DOB, string Email, string Phone, string KYCStatus);
    public async Task<IActionResult> Update(int id, UpdateCustomerRequest req)
    {
        var result = await _customer.UpdateCustomerAsync(id, req.FirstName, req.LastName, req.Gender, req.DOB, req.Email, req.Phone, req.KYCStatus);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _customer.GetCustomerDetailsAsync(id);
        return details != null ? Ok(details) : NotFound("Customer not found.");
    }

    public async Task<IActionResult> Search(string query)
    {
        var results = await _customer.SearchCustomersAsync(query);
        return Ok(results);
    }

    public async Task<IActionResult> ListAll()
    {
        var list = await _customer.ListAllCustomersAsync();
        return Ok(list);
    }

    public record AddressRequest(string AddressLine1, string? AddressLine2, string City, string State, string PostalCode, string Country, bool IsPrimary);
    public async Task<IActionResult> AddAddress(int id, AddressRequest req)
    {
        var result = await _customer.AddOrUpdateAddressAsync(id, req.AddressLine1, req.AddressLine2, req.City, req.State, req.PostalCode, req.Country, req.IsPrimary);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record NomineeRequest(string NomineeName, string? Relationship, bool IsPrimary, int? AccountId);
    public async Task<IActionResult> AddNominee(int id, NomineeRequest req)
    {
        var result = await _customer.AddNomineeAsync(id, req.NomineeName, req.Relationship, req.AccountId, req.IsPrimary);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record StatusRequest(bool IsActive);
    public async Task<IActionResult> SetStatus(int id, StatusRequest req)
    {
        var result = await _customer.SetStatusAsync(id, req.IsActive);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public record PhotoRequest(string PhotoUrl);
    public async Task<IActionResult> UploadPhoto(int id, PhotoRequest req)
    {
        var result = await _customer.UploadPhotoAsync(id, req.PhotoUrl);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetAddresses(int id)
    {
        var result = await _customer.GetAddressesAsync(id);
        return Ok(result);
    }

    public async Task<IActionResult> GetNominees(int id)
    {
        var result = await _customer.GetNomineesAsync(id);
        return Ok(result);
    }

    public async Task<IActionResult> SetPrimaryNominee(int id, int nomineeId)
    {
        var result = await _customer.SetPrimaryNomineeAsync(id, nomineeId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> DeleteNominee(int id, int nomineeId)
    {
        var result = await _customer.DeleteNomineeAsync(id, nomineeId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> DeleteAddress(int id, int addressId)
    {
        var result = await _customer.DeleteAddressAsync(id, addressId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    public async Task<IActionResult> GetApplication(int id)
    {
        var app = await _customer.GetAccountOpeningApplicationByCustomerIdAsync(id);
        return app != null ? Ok(app) : NotFound("Application not found.");
    }

    public record ResubmitAppRequest(string PanNumber, string AadhaarNumber, string? DrivingLicenceNumber, string? PassportNumber);
    public async Task<IActionResult> ResubmitApplication(int id, ResubmitAppRequest req)
    {
        var result = await _customer.ResubmitApplicationAsync(id, req.PanNumber, req.AadhaarNumber, req.DrivingLicenceNumber, req.PassportNumber);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
