using System;
using System.Configuration;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace banking_frontend.Helpers
{
    public static class ApiClient
    {
        private static readonly HttpClient _client = new HttpClient();
        private static readonly string ApiBaseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "http://localhost:5000/api/";

        static ApiClient()
        {
            // Set timeout
            _client.Timeout = TimeSpan.FromSeconds(30);
        }

        public static async Task<ApiResponse<TRes>> PostAsync<TReq, TRes>(string endpoint, TReq data, string token = null)
        {
            try
            {
                var url = ApiBaseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Post, url);
                request.Content = content;

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _client.SendAsync(request).ConfigureAwait(false);
                var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<TRes>(responseContent);
                    return new ApiResponse<TRes>(true, "Success", result);
                }
                else
                {
                    // Attempt to parse standard backend error format
                    string errorMsg = "API request failed with status: " + response.StatusCode;
                    try
                    {
                        var errorObj = JsonConvert.DeserializeAnonymousType(responseContent, new { Message = "" });
                        if (errorObj != null && !string.IsNullOrEmpty(errorObj.Message))
                        {
                            errorMsg = errorObj.Message;
                        }
                    }
                    catch { }

                    return new ApiResponse<TRes>(false, errorMsg, default(TRes));
                }
            }
            catch (Exception ex)
            {
                return new ApiResponse<TRes>(false, "Connection error: " + ex.Message, default(TRes));
            }
        }

        public static async Task<ApiResponse<TRes>> GetAsync<TRes>(string endpoint, string token = null)
        {
            try
            {
                var url = ApiBaseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
                var request = new HttpRequestMessage(HttpMethod.Get, url);

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _client.SendAsync(request).ConfigureAwait(false);
                var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<TRes>(responseContent);
                    return new ApiResponse<TRes>(true, "Success", result);
                }
                else
                {
                    string errorMsg = "API request failed with status: " + response.StatusCode;
                    try
                    {
                        var errorObj = JsonConvert.DeserializeAnonymousType(responseContent, new { Message = "" });
                        if (errorObj != null && !string.IsNullOrEmpty(errorObj.Message))
                        {
                            errorMsg = errorObj.Message;
                        }
                    }
                    catch { }

                    return new ApiResponse<TRes>(false, errorMsg, default(TRes));
                }
            }
            catch (Exception ex)
            {
                return new ApiResponse<TRes>(false, "Connection error: " + ex.Message, default(TRes));
            }
        }

        public static async Task<ApiResponse<TRes>> DeleteAsync<TRes>(string endpoint, string token = null)
        {
            try
            {
                var url = ApiBaseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
                var request = new HttpRequestMessage(HttpMethod.Delete, url);

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _client.SendAsync(request).ConfigureAwait(false);
                var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<TRes>(responseContent);
                    return new ApiResponse<TRes>(true, "Success", result);
                }
                else
                {
                    string errorMsg = "API request failed with status: " + response.StatusCode;
                    try
                    {
                        var errorObj = JsonConvert.DeserializeAnonymousType(responseContent, new { Message = "" });
                        if (errorObj != null && !string.IsNullOrEmpty(errorObj.Message))
                        {
                            errorMsg = errorObj.Message;
                        }
                    }
                    catch { }

                    return new ApiResponse<TRes>(false, errorMsg, default(TRes));
                }
            }
            catch (Exception ex)
            {
                return new ApiResponse<TRes>(false, "Connection error: " + ex.Message, default(TRes));
            }
        }

        public static async Task<ApiResponse<TRes>> PutAsync<TReq, TRes>(string endpoint, TReq data, string token = null)
        {
            try
            {
                var url = ApiBaseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Put, url);
                request.Content = content;

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await _client.SendAsync(request).ConfigureAwait(false);
                var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<TRes>(responseContent);
                    return new ApiResponse<TRes>(true, "Success", result);
                }
                else
                {
                    string errorMsg = "API request failed with status: " + response.StatusCode;
                    try
                    {
                        var errorObj = JsonConvert.DeserializeAnonymousType(responseContent, new { Message = "" });
                        if (errorObj != null && !string.IsNullOrEmpty(errorObj.Message))
                        {
                            errorMsg = errorObj.Message;
                        }
                    }
                    catch { }

                    return new ApiResponse<TRes>(false, errorMsg, default(TRes));
                }
            }
            catch (Exception ex)
            {
                return new ApiResponse<TRes>(false, "Connection error: " + ex.Message, default(TRes));
            }
        }
    }

    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }

        public ApiResponse(bool success, string message, T data)
        {
            Success = success;
            Message = message;
            Data = data;
        }
    }

    // Helper request and response record representations mapping to backend
    public class RegisterRequestPayload
    {
        public string Username { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
    }

    public class LoginRequestPayload
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class ForgotRequestPayload
    {
        public string Email { get; set; }
    }

    public class ResetRequestPayload
    {
        public string Token { get; set; }
        public string NewPassword { get; set; }
    }

    public class AuthResultResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public int? UserId { get; set; }
    }

    public class CurrentUserResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public int? CustomerId { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }

    public class RefreshRequestPayload
    {
        public string RefreshToken { get; set; }
    }

    public class AccountDto
    {
        public int AccountId { get; set; }
        public string AccountNumber { get; set; }
        public string AccountType { get; set; }
        public decimal Balance { get; set; }
        public decimal MinimumBalance { get; set; }
        public decimal InterestRate { get; set; }
        public string Status { get; set; }
    }

    public class FDDto
    {
        public int FDId { get; set; }
        public int FundingAccountId { get; set; }
        public string FundingAccountNumber { get; set; }
        public string AccountNumber { get; set; }
        public int BranchId { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MaturityAmount { get; set; }
        public DateTime MaturityDate { get; set; }
        public string Status { get; set; }
        public bool AutoRenewal { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedDate { get; set; }
    }

    public class FDResultResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int? FDId { get; set; }
    }

    public class CardDto
    {
        public int CardId { get; set; }
        public int AccountId { get; set; }
        public string CardNumber { get; set; }
        public string CardType { get; set; }
        public DateTime ExpiryDate { get; set; }
        public string CVV { get; set; }
        public string PIN { get; set; }
        public string Status { get; set; }
        public DateTime IssuedDate { get; set; }
    }

    public class LoanDto
    {
        public int LoanId { get; set; }
        public int CustomerId { get; set; }
        public int BranchId { get; set; }
        public decimal LoanAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal RemainingBalance { get; set; }
        public string Status { get; set; }
        public string RejectionReason { get; set; }
        public DateTime AppliedDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime? ClosedDate { get; set; }
    }

    public class LoanResultResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int? LoanId { get; set; }
    }

    public class NotificationDto
    {
        public int NotificationId { get; set; }
        public int CustomerId { get; set; }
        public string NotificationType { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BeneficiaryDto
    {
        public int BeneficiaryId { get; set; }
        public int CustomerId { get; set; }
        public int BeneficiaryAccountId { get; set; }
        public string Nickname { get; set; }
        public string BeneficiaryType { get; set; }
        public string BankName { get; set; }
        public string IFSCcode { get; set; }
        public bool IsActive { get; set; }
        public string BeneficiaryAccountNumber { get; set; } // Map if returned or calculated
    }

    public class TransactionDto
    {
        public long TransactionId { get; set; }
        public string TransactionNumber { get; set; }
        public int? FromAccountId { get; set; }
        public int? ToAccountId { get; set; }
        public string TransactionType { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CustomerProfileDto
    {
        public int CustomerId { get; set; }
        public string CustomerNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Gender { get; set; }
        public DateTime DOB { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string CustomerType { get; set; }
        public string KYCStatus { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

