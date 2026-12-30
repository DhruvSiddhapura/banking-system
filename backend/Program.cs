using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using asp.Helpers;
using asp.Controllers.Auth;
using asp.Controllers.Customer;
using asp.Controllers.Admin;

var builder = WebApplication.CreateBuilder(args);

// Add basic support
builder.Services.AddAuthorization();
builder.Services.AddControllers();

// Configure CORS Policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configure JWT Authentication
var secret = builder.Configuration["Jwt:Secret"] ?? "e490424a72a90981cf3969bf413edbce95e6aec243960d7de999c98a915134ac08f917f452fada8c1e32648c947e757da7b3a581a4db565f4118cf07023fa6b3";
var issuer = builder.Configuration["Jwt:Issuer"] ?? "BankingSystem";
var audience = builder.Configuration["Jwt:Audience"] ?? "BankingSystemClients";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
    };
});

// Initialize the static registries (ServiceManager first, then ControllerManager)
ServiceManager.Initialize(builder.Configuration);
ControllerManager.Initialize();

// Ensure CreditFacilities and CreditCardApplications tables have DEFAULT constraints
try
{
    using var dbConn = new Microsoft.Data.SqlClient.SqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"));
    dbConn.Open();
    using var dbCmd = dbConn.CreateCommand();
    dbCmd.CommandText = @"
        IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CreditFacilities')
        BEGIN
            IF NOT EXISTS (
                SELECT * FROM sys.default_constraints 
                WHERE parent_object_id = OBJECT_ID('CreditFacilities') 
                AND col_name(parent_object_id, parent_column_id) = 'OutstandingBalance'
            )
            BEGIN
                ALTER TABLE CreditFacilities ADD CONSTRAINT DF_CreditFacilities_OutstandingBalance DEFAULT 0.00 FOR OutstandingBalance;
            END

            IF NOT EXISTS (
                SELECT * FROM sys.default_constraints 
                WHERE parent_object_id = OBJECT_ID('CreditFacilities') 
                AND col_name(parent_object_id, parent_column_id) = 'AppliedDate'
            )
            BEGIN
                ALTER TABLE CreditFacilities ADD CONSTRAINT DF_CreditFacilities_AppliedDate DEFAULT SYSUTCDATETIME() FOR AppliedDate;
            END
        END

        IF EXISTS (SELECT * FROM sys.tables WHERE name = 'CreditCardApplications')
        BEGIN
            IF NOT EXISTS (
                SELECT * FROM sys.default_constraints 
                WHERE parent_object_id = OBJECT_ID('CreditCardApplications') 
                AND col_name(parent_object_id, parent_column_id) = 'AppliedDate'
            )
            BEGIN
                ALTER TABLE CreditCardApplications ADD CONSTRAINT DF_CreditCardApplications_AppliedDate DEFAULT SYSUTCDATETIME() FOR AppliedDate;
            END
        END";
    dbCmd.ExecuteNonQuery();
}
catch (Exception ex)
{
    Console.WriteLine($"DB Migration Notice: {ex.Message}");
}

var app = builder.Build();

app.UseRouting();

// Enable CORS
app.UseCors("AllowAll");

// Authentication & Authorization middlewares
app.UseAuthentication();
app.UseAuthorization();


// ==========================================
// AUTH APIs
// ==========================================

app.MapPost("/api/auth/register", async (AuthController.RegisterRequest req) => 
    (await ControllerManager.Auth.Register(req)).ToResult());

app.MapPost("/api/auth/link-customer", async (AuthController.LinkRequest req) => 
    (await ControllerManager.Auth.LinkCustomer(req)).ToResult());

app.MapPost("/api/auth/login", async (AuthController.LoginRequest req) => 
    (await ControllerManager.Auth.Login(req)).ToResult());

app.MapPost("/api/auth/refresh", async (AuthController.RefreshRequest req) => 
    (await ControllerManager.Auth.Refresh(req)).ToResult());

app.MapPost("/api/auth/logout", async (AuthController.LogoutRequest req) => 
    (await ControllerManager.Auth.Logout(req)).ToResult());

app.MapPost("/api/auth/change-password", async (ClaimsPrincipal user, AuthController.ChangePasswordRequest req) => 
    (await ControllerManager.Auth.ChangePassword(user, req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/auth/forgot-password", async (AuthController.ForgotRequest req) => 
    (await ControllerManager.Auth.ForgotPassword(req)).ToResult());

app.MapPost("/api/auth/reset-password", async (AuthController.ResetRequest req) => 
    (await ControllerManager.Auth.ResetPassword(req)).ToResult());

app.MapGet("/api/auth/sessions/current", async (ClaimsPrincipal user) => 
    (await ControllerManager.Auth.GetCurrentUser(user)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/auth/username-available", async (string username) => 
    (await ControllerManager.Auth.CheckUsername(username)).ToResult());

app.MapPost("/api/auth/users/{id}/unlock", async (int id) => 
    (await ControllerManager.Auth.UnlockUser(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

// ----------------------------------------
// ADMIN APIs
// ----------------------------------------

app.MapGet("/api/admin/statistics", async () => 
    (await ControllerManager.Admin.GetStatistics()).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/dashboard", async () => 
    (await ControllerManager.Admin.GetDashboard()).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/requests", async () => 
    (await ControllerManager.Admin.GetRequests()).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/{id}/approve", async (string id) => 
    (await ControllerManager.Admin.Approve(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/{id}/reject", async (string id, AdminController.RejectRequest req) => 
    (await ControllerManager.Admin.Reject(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/kyc/{id}/approve", async (int id) => 
    (await ControllerManager.Admin.ApproveKyc(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/kyc/{id}/reject", async (int id, AdminController.RejectAppRequest req) => 
    (await ControllerManager.Admin.RejectKyc(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/account/{id}/approve", async (int id) => 
    (await ControllerManager.Admin.ApproveAccount(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/requests/account/{id}/reject", async (int id, AdminController.RejectAppRequest req) => 
    (await ControllerManager.Admin.RejectAccount(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/summary/{entity}", async (string entity) => 
    (await ControllerManager.Admin.GetEntitySummary(entity)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/accounts", async (string? status, string? type, string? search) => 
    (await ControllerManager.Admin.ListAccounts(status, type, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/cards", async (string? status, string? search) => 
    (await ControllerManager.Admin.ListCards(status, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/loans", async (string? status, string? search) => 
    (await ControllerManager.Admin.ListLoans(status, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/fds", async (string? status, string? search) => 
    (await ControllerManager.Admin.ListFDs(status, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/transactions", async (string? type, string? status, string? search) => 
    (await ControllerManager.Admin.ListTransactions(type, status, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/users", async (string? role, string? search) => 
    (await ControllerManager.Admin.ListUsers(role, search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/admin/beneficiaries", async (string? search) => 
    (await ControllerManager.Admin.ListBeneficiaries(search)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/admin/loans/{id}/close", async (int id) => 
    (await ControllerManager.Admin.CloseLoan(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/audit/logs", async (int? userId, string? module, DateTime? fromDate, DateTime? toDate, string? search, string? action, string? performedBy, string? status) => 
    (await ControllerManager.Audit.GetLogs(userId, module, fromDate, toDate, search, action, performedBy, status)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/audit/stats", async () => 
    (await ControllerManager.Audit.GetOverviewStats()).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

// ----------------------------------------
// ACCOUNTS - ACCOUNTS APIs
// ----------------------------------------

app.MapPost("/api/accounts/open", async (AccountController.OpenAccountRequest req) => 
    (await ControllerManager.Account.Open(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/accounts/request-open", async (AccountController.RequestOpenRequest req) => 
    (await ControllerManager.Account.RequestOpen(req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/accounts/customer/{customerId}", async (int customerId) => 
    (await ControllerManager.Account.ListForCustomer(customerId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/accounts/{id}", async (int id) => 
    (await ControllerManager.Account.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/accounts/search", async (string accountNumber) => 
    (await ControllerManager.Account.Search(accountNumber)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/accounts/{id}/balance", async (int id) => 
    (await ControllerManager.Account.GetBalance(id)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/accounts/{id}/status", async (int id, AccountController.StatusRequest req) => 
    (await ControllerManager.Account.SetStatus(id, req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/accounts/{id}/minimum-balance", async (int id, AccountController.MinimumBalanceRequest req) => 
    (await ControllerManager.Account.SetMinimumBalance(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapGet("/api/accounts/{id}/validate", async (int customerId, int id) => 
    (await ControllerManager.Account.ValidateOwnership(customerId, id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/accounts/{id}/calculate-interest", async (int id) => 
    (await ControllerManager.Account.CalculateInterest(id)).ToResult())
   .RequireAuthorization();

// ----------------------------------------
// BENEFICIARIES APIs
// ----------------------------------------


app.MapPost("/api/beneficiaries", async (BeneficiaryController.AddBeneficiaryRequest req) => 
    (await ControllerManager.Beneficiary.Add(req)).ToResult())
   .RequireAuthorization();

app.MapDelete("/api/beneficiaries/{id}", async (int id, int customerId) => 
    (await ControllerManager.Beneficiary.Remove(id, customerId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/beneficiaries/customer/{customerId}", async (int customerId) => 
    (await ControllerManager.Beneficiary.ListForCustomer(customerId)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/beneficiaries/{id}/nickname", async (int id, BeneficiaryController.NicknameRequest req) => 
    (await ControllerManager.Beneficiary.UpdateNickname(id, req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/beneficiaries/{id}/status", async (int id, BeneficiaryController.StatusRequest req) => 
    (await ControllerManager.Beneficiary.UpdateStatus(id, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/branches/ifsc/{ifscCode}", async (string ifscCode) => 
    {
        var result = await ServiceManager.Beneficiary.GetBranchByIFSCAsync(ifscCode);
        return result != null ? Results.Ok(result) : Results.NotFound("Branch not found for the given IFSC code.");
    })
    .RequireAuthorization();



// ----------------------------------------
// CUSTOMERS APIs
// ----------------------------------------

app.MapPost("/api/customers", async (CustomerController.CreateCustomerRequest req) => 
    (await ControllerManager.Customer.Create(req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/customers/{id}", async (int id, CustomerController.UpdateCustomerRequest req) => 
    (await ControllerManager.Customer.Update(id, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers/{id}", async (int id) => 
    (await ControllerManager.Customer.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers/search", async (string query) => 
    (await ControllerManager.Customer.Search(query)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers", async () => 
    (await ControllerManager.Customer.ListAll()).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/customers/{id}/address", async (int id, CustomerController.AddressRequest req) => 
    (await ControllerManager.Customer.AddAddress(id, req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/customers/{id}/nominees", async (int id, CustomerController.NomineeRequest req) => 
    (await ControllerManager.Customer.AddNominee(id, req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/customers/{id}/status", async (int id, CustomerController.StatusRequest req) => 
    (await ControllerManager.Customer.SetStatus(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/customers/{id}/photo", async (int id, CustomerController.PhotoRequest req) => 
    (await ControllerManager.Customer.UploadPhoto(id, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers/{id}/addresses", async (int id) => 
    (await ControllerManager.Customer.GetAddresses(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers/{id}/nominees", async (int id) => 
    (await ControllerManager.Customer.GetNominees(id)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/customers/{id}/nominee/{nomineeId}/primary", async (int id, int nomineeId) => 
    (await ControllerManager.Customer.SetPrimaryNominee(id, nomineeId)).ToResult())
   .RequireAuthorization();

app.MapDelete("/api/customers/{id}/nominee/{nomineeId}", async (int id, int nomineeId) => 
    (await ControllerManager.Customer.DeleteNominee(id, nomineeId)).ToResult())
   .RequireAuthorization();

app.MapDelete("/api/customers/{id}/address/{addressId}", async (int id, int addressId) => 
    (await ControllerManager.Customer.DeleteAddress(id, addressId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/customers/{id}/application", async (int id) => 
    (await ControllerManager.Customer.GetApplication(id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/customers/{id}/application/resubmit", async (int id, CustomerController.ResubmitAppRequest req) => 
    (await ControllerManager.Customer.ResubmitApplication(id, req)).ToResult())
   .RequireAuthorization();



// ----------------------------------------
// NOTIFICATIONS APIs
// ----------------------------------------

app.MapGet("/api/notifications", async (ClaimsPrincipal user) => 
    (await ControllerManager.Notification.GetNotifications(user)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/notifications/{id}/read", async (long id, ClaimsPrincipal user) => 
    (await ControllerManager.Notification.MarkAsRead(id, user)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/notifications/read-all", async (ClaimsPrincipal user) => 
    (await ControllerManager.Notification.MarkAllAsRead(user)).ToResult())
   .RequireAuthorization();

app.MapDelete("/api/notifications/{id}", async (long id, ClaimsPrincipal user) => 
    (await ControllerManager.Notification.Delete(id, user)).ToResult())
   .RequireAuthorization();

app.MapDelete("/api/notifications", async (ClaimsPrincipal user) => 
    (await ControllerManager.Notification.ClearAll(user)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// PROFILE APIs
// ----------------------------------------

app.MapGet("/api/profiles/me", async (ClaimsPrincipal user) => 
    (await ControllerManager.Profile.GetMyProfile(user)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/profiles/me", async (ClaimsPrincipal user, ProfileController.UpdateProfileRequest req) => 
    (await ControllerManager.Profile.UpdateMyProfile(user, req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/profiles/me/photo", async (ClaimsPrincipal user, ProfileController.PhotoRequest req) => 
    (await ControllerManager.Profile.UploadPhoto(user, req)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// STATEMENTS APIs
// ----------------------------------------

app.MapPost("/api/statements/request", async (ClaimsPrincipal user, StatementController.StatementRequestModel req) => 
    (await ControllerManager.Statement.RequestStatement(user, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/statements/history", async (ClaimsPrincipal user) => 
    (await ControllerManager.Statement.GetHistory(user)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// TRANSACTIONS APIs
// ----------------------------------------

app.MapPost("/api/transactions/deposit", async (TransactionController.DepositRequest req) => 
    (await ControllerManager.Transaction.Deposit(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/transactions/withdraw", async (TransactionController.WithdrawRequest req) => 
    (await ControllerManager.Transaction.Withdraw(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/transactions/transfer", async (TransactionController.TransferRequest req) => 
    (await ControllerManager.Transaction.Transfer(req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/transactions/{id}", async (int id) => 
    (await ControllerManager.Transaction.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/transactions/history", async (int accountId, string? type, DateTime? fromDate, DateTime? toDate) => 
    (await ControllerManager.Transaction.GetHistory(accountId, type, fromDate, toDate)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/transactions/statement/mini/{accountId}", async (int accountId) => 
    (await ControllerManager.Transaction.GetMiniStatement(accountId)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/transactions/{id}/reverse", async (long id) => 
    (await ControllerManager.Transaction.Reverse(id)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// CARDS APIs
// ----------------------------------------

app.MapPost("/api/cards/issue", async (CardController.IssueCardRequest req) => 
    (await ControllerManager.Card.Issue(req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/cards/{id}/status", async (int id, CardController.StatusRequest req) => 
    (await ControllerManager.Card.UpdateStatus(id, req)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/cards/{id}/pin", async (int id, CardController.PinRequest req) => 
    (await ControllerManager.Card.ChangePin(id, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/cards/{id}", async (int id) => 
    (await ControllerManager.Card.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/cards/account/{accountId}", async (int accountId) => 
    (await ControllerManager.Card.ListForAccount(accountId)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/{id}/pay-bill", async (int id, CardController.PayBillRequest req) => 
    (await ControllerManager.Card.PayBill(id, req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/simulate-purchase", async (CardController.SimulatePurchaseRequest req) => 
    (await ControllerManager.Card.SimulatePurchase(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/transfer", async (CardController.CardTransferRequest req) => 
    (await ControllerManager.Card.CardTransfer(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/facility/apply", async (CardController.ApplyFacilityRequest req) => 
    (await ControllerManager.Card.ApplyCreditFacility(req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/cards/facility/active/{customerId}", async (int customerId) => 
    (await ControllerManager.Card.GetCreditFacility(customerId)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/facility/{id}/late-penalty", async (int id) => 
    (await ControllerManager.Card.ApplyLatePenalty(id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/facility/{id}/pay-bill", async (int id, CardController.PayBillRequest req) => 
    (await ControllerManager.Card.PayFacilityBill(id, req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/credit-card/apply", async (int customerId) => 
    (await ControllerManager.Card.ApplyCreditCard(customerId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/cards/credit-card/pending/{customerId}", async (int customerId) => 
    (await ControllerManager.Card.GetPendingCreditCardApplication(customerId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/cards/customer/{customerId}", async (int customerId) => 
    (await ControllerManager.Card.ListForCustomer(customerId)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/cards/{id}/reveal", async (int id, CardController.RevealCardRequest req) => 
    (await ControllerManager.Card.RevealCard(id, req)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// LOANS APIs
// ----------------------------------------

app.MapPost("/api/loans/apply", async (LoanController.ApplyLoanRequest req) => 
    (await ControllerManager.Loan.Apply(req)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/loans/{id}/approve", async (int id) => 
    (await ControllerManager.Loan.Approve(id)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/loans/{id}/reject", async (int id, LoanController.RejectRequest req) => 
    (await ControllerManager.Loan.Reject(id, req)).ToResult())
   .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapPost("/api/loans/{id}/pay-emi", async (int id, LoanController.PayEmiRequest req) => 
    (await ControllerManager.Loan.PayEmi(id, req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/loans/{id}", async (int id) => 
    (await ControllerManager.Loan.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/loans/history/customer/{customerId}", async (int customerId) => 
    (await ControllerManager.Loan.GetHistory(customerId)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/loans/{id}/schedule", async (int id) => 
    (await ControllerManager.Loan.GetSchedule(id)).ToResult())
   .RequireAuthorization();


// ----------------------------------------
// FIXED DEPOSITS APIs
// ----------------------------------------

app.MapPost("/api/fds/create", async (FDController.CreateFDRequest req) => 
    (await ControllerManager.FD.Create(req)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/fds/{id}", async (int id) => 
    (await ControllerManager.FD.GetDetails(id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/fds/{id}/close", async (int id) => 
    (await ControllerManager.FD.Close(id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/fds/{id}/settle", async (int id) => 
    (await ControllerManager.FD.Settle(id)).ToResult())
   .RequireAuthorization();

app.MapPost("/api/fds/{id}/renew", async (int id) => 
    (await ControllerManager.FD.Renew(id)).ToResult())
   .RequireAuthorization();

app.MapGet("/api/fds/customer/{customerId}", async (int customerId) => 
    (await ControllerManager.FD.ListForCustomer(customerId)).ToResult())
   .RequireAuthorization();

app.MapPut("/api/fds/{id}/toggle-renewal", async (int id) => 
    (await ControllerManager.FD.ToggleAutoRenewal(id)).ToResult())
   .RequireAuthorization();


app.Run();
