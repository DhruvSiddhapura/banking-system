using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record AccountResult(bool Success, string Message, int? AccountId = null, decimal? Balance = null);

public class AccountService
{
    private readonly DbConnection _db;

    public AccountService(DbConnection db)
    {
        _db = db;
    }

    public async Task<AccountResult> OpenAccountAsync(int customerId, string accountType, int branchId, decimal initialBalance = 0, decimal minimumBalance = 0)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Rule 15.4 / 15.3 check: KYC Status = Verified and Customer is active before opening account
        var custCmd = new SqlCommand("SELECT KYCStatus, IsActive FROM Customers WHERE CustomerId = @CustomerId", conn);
        custCmd.Parameters.AddWithValue("@CustomerId", customerId);
        
        string? kycStatus = null;
        bool isCustActive = false;

        using (var reader = await custCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                kycStatus = reader.GetString(0);
                isCustActive = reader.GetBoolean(1);
            }
        }

        if (kycStatus == null)
        {
            return new AccountResult(false, "Customer record not found.");
        }

        if (!isCustActive)
        {
            return new AccountResult(false, "Cannot open an account for a deactivated customer.");
        }

        if (kycStatus != "Verified")
        {
            return new AccountResult(false, $"KYC status is '{kycStatus}'. A customer must be KYC-Verified before opening an account.");
        }

        // Generate unique AccountNumber
        string accountNumber;
        bool isUnique = false;
        var rng = new Random();
        do
        {
            accountNumber = "ACCT" + rng.Next(10000000, 99999999);
            var uniqueCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE AccountNumber = @AccNum", conn);
            uniqueCmd.Parameters.AddWithValue("@AccNum", accountNumber);
            isUnique = (int)(await uniqueCmd.ExecuteScalarAsync() ?? 0) == 0;
        } while (!isUnique);

        // Verify Branch exists
        var branchCmd = new SqlCommand("SELECT COUNT(1) FROM Branches WHERE BranchId = @BranchId AND IsActive = 1", conn);
        branchCmd.Parameters.AddWithValue("@BranchId", branchId);
        if ((int)(await branchCmd.ExecuteScalarAsync() ?? 0) == 0)
        {
            return new AccountResult(false, "Active home branch not found.");
        }

        // Default interest rate if Savings vs Current
        decimal interestRate = accountType == "Savings" ? 4.00m : 0.00m;

        // Insert Account
        var cmd = new SqlCommand(
            "INSERT INTO Accounts (AccountNumber, CustomerId, AccountType, BranchId, Balance, MinimumBalance, InterestRate, Status, OpenedDate) " +
            "VALUES (@AccountNumber, @CustomerId, @AccountType, @BranchId, @Balance, @MinimumBalance, @InterestRate, 'Active', SYSUTCDATETIME()); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@AccountNumber", accountNumber);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@AccountType", accountType);
        cmd.Parameters.AddWithValue("@BranchId", branchId);
        cmd.Parameters.AddWithValue("@Balance", initialBalance);
        cmd.Parameters.AddWithValue("@MinimumBalance", minimumBalance);
        cmd.Parameters.AddWithValue("@InterestRate", interestRate);

        var accountId = (int)await cmd.ExecuteScalarAsync()!;

        // Send Notification
        string last4 = accountNumber.Length >= 4 ? accountNumber.Substring(accountNumber.Length - 4) : "";
        string notifMsg = $"A new {accountType} account ending in {last4} has been successfully opened.";
        await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Account", notifMsg);

        return new AccountResult(true, $"Account opened successfully with Account Number: {accountNumber}.", accountId);
    }

    public async Task<AccountResult> RequestOpenAccountAsync(int customerId, string accountType, decimal initialDeposit)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var custCmd = new SqlCommand("SELECT KYCStatus, IsActive FROM Customers WHERE CustomerId = @CustomerId", conn);
        custCmd.Parameters.AddWithValue("@CustomerId", customerId);
        
        string? kycStatus = null;
        bool isCustActive = false;

        using (var reader = await custCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                kycStatus = reader.GetString(0);
                isCustActive = reader.GetBoolean(1);
            }
        }

        if (kycStatus == null)
        {
            return new AccountResult(false, "Customer record not found.");
        }

        if (!isCustActive)
        {
            return new AccountResult(false, "Cannot request an account for a deactivated customer.");
        }

        if (kycStatus != "Verified")
        {
            return new AccountResult(false, $"Your KYC status is '{kycStatus}'. You must be KYC-Verified before requesting to open another account.");
        }

        var rng = new Random();
        string appNumber = "ATB-APP-" + DateTime.UtcNow.Year + "-" + rng.Next(100000, 999999);
        string dbAccountType = (accountType == "Checking" || accountType == "Current") ? "Current" : "Savings";

        var insertCmd = new SqlCommand(
            "INSERT INTO AccountOpeningApplications (ApplicationNumber, CustomerId, RequestedAccountType, InitialDeposit, Currency, KycStatus, AccountStatus, OverallStatus, SubmittedAt, KycReviewedAt, KycReviewedBy) " +
            "VALUES (@AppNum, @CustomerId, @AccountType, @Deposit, 'INR', 'Approved', 'Pending', 'UnderReview', SYSUTCDATETIME(), SYSUTCDATETIME(), 'System')", conn);
        insertCmd.Parameters.AddWithValue("@AppNum", appNumber);
        insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
        insertCmd.Parameters.AddWithValue("@AccountType", dbAccountType);
        insertCmd.Parameters.AddWithValue("@Deposit", initialDeposit);

        await insertCmd.ExecuteNonQueryAsync();

        await ServiceManager.Notification.SendNotificationToAdminsAsync("NewAccountRequest", $"Customer ID {customerId} has requested to open a new {dbAccountType} account.");

        return new AccountResult(true, "Your request to open a new account has been successfully submitted to the admin for approval.");
    }

    public async Task<List<object>> ListCustomerAccountsAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT a.AccountId, a.AccountNumber, a.AccountType, a.Balance, a.MinimumBalance, a.Status, b.BranchName " +
            "FROM Accounts a JOIN Branches b ON a.BranchId = b.BranchId WHERE a.CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var accounts = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                accounts.Add(new
                {
                    AccountId = reader.GetInt32(0),
                    AccountNumber = reader.GetString(1),
                    AccountType = reader.GetString(2),
                    Balance = reader.GetDecimal(3),
                    MinimumBalance = reader.GetDecimal(4),
                    Status = reader.GetString(5),
                    BranchName = reader.GetString(6)
                });
            }
        }
        return accounts;
    }

    public async Task<object?> GetAccountDetailsAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT a.AccountId, a.AccountNumber, a.CustomerId, a.AccountType, a.BranchId, a.Balance, a.MinimumBalance, a.InterestRate, a.Status, a.OpenedDate, b.BranchName, b.IFSCCode " +
            "FROM Accounts a JOIN Branches b ON a.BranchId = b.BranchId WHERE a.AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        object? account = null;
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                account = new
                {
                    AccountId = reader.GetInt32(0),
                    AccountNumber = reader.GetString(1),
                    CustomerId = reader.GetInt32(2),
                    AccountType = reader.GetString(3),
                    BranchId = reader.GetInt32(4),
                    Balance = reader.GetDecimal(5),
                    MinimumBalance = reader.GetDecimal(6),
                    InterestRate = reader.IsDBNull(7) ? 0.00m : reader.GetDecimal(7),
                    Status = reader.GetString(8),
                    OpenedDate = reader.GetDateTime(9),
                    BranchName = reader.GetString(10),
                    IFSCCode = reader.GetString(11)
                };
            }
        }
        return account;
    }

    public async Task<object?> SearchAccountByNumberAsync(string accountNumber)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT a.AccountId, a.AccountNumber, a.AccountType, a.Balance, a.Status, c.FirstName + ' ' + c.LastName AS CustomerName " +
            "FROM Accounts a JOIN Customers c ON a.CustomerId = c.CustomerId WHERE a.AccountNumber = @AccNum", conn);
        cmd.Parameters.AddWithValue("@AccNum", accountNumber);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                AccountId = reader.GetInt32(0),
                AccountNumber = reader.GetString(1),
                AccountType = reader.GetString(2),
                Balance = reader.GetDecimal(3),
                Status = reader.GetString(4),
                CustomerName = reader.GetString(5)
            };
        }
        return null;
    }

    public async Task<AccountResult> GetBalanceAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT Balance FROM Accounts WHERE AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);
        var balance = await cmd.ExecuteScalarAsync();

        if (balance == null) return new AccountResult(false, "Account not found.");
        return new AccountResult(true, "Balance retrieved successfully.", Balance: (decimal)balance);
    }

    public async Task<AccountResult> UpdateStatusAsync(int accountId, string status)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Fetch details for notification
        var detailsCmd = new SqlCommand("SELECT CustomerId, AccountNumber, Balance FROM Accounts WHERE AccountId = @AccountId", conn);
        detailsCmd.Parameters.AddWithValue("@AccountId", accountId);
        int customerId = 0;
        string? accNum = null;
        decimal balance = 0;

        using (var reader = await detailsCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                customerId = reader.GetInt32(0);
                accNum = reader.GetString(1);
                balance = reader.GetDecimal(2);
            }
        }

        if (accNum == null) return new AccountResult(false, "Account not found.");

        // Rule 15.4: An account cannot be closed while its balance is non-zero
        if (status == "Closed")
        {
            if (balance > 0)
            {
                return new AccountResult(false, "Account cannot be closed while its balance is non-zero. Transfer funds out first.");
            }
        }

        var cmd = new SqlCommand(
            "UPDATE Accounts SET Status = @Status, " +
            "ClosedDate = CASE WHEN @Status = 'Closed' THEN SYSUTCDATETIME() ELSE ClosedDate END " +
            "WHERE AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new AccountResult(false, "Account not found.");

        // Send Notification
        if (customerId > 0)
        {
            string last4 = accNum.Length >= 4 ? accNum.Substring(accNum.Length - 4) : "";
            string notifMsg = $"Your account ending in {last4} status has been updated to {status}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Account", notifMsg);

            if (status == "Closed")
            {
                // Notify Admins
                await ServiceManager.Notification.SendNotificationToAdminsAsync("AccountClosureRequest", $"Account ending in {last4} has been closed by Customer ID {customerId}.");
            }
        }

        string auditAction = (status == "Frozen") ? "FreezeAccount" : (status == "Closed" ? "CloseAccount" : "UpdateAccountStatus");
        _ = ServiceManager.Audit.LogAuditAsync(customerId > 0 ? customerId : null, "Account", auditAction, "Account", accountId.ToString(), "Success", $"Account status updated to {status}");

        return new AccountResult(true, $"Account status successfully updated to '{status}'.");
    }

    public async Task<AccountResult> SetMinimumBalanceAsync(int accountId, decimal amount)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Accounts SET MinimumBalance = @Amount WHERE AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@Amount", amount);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new AccountResult(false, "Account not found.");
        return new AccountResult(true, "Minimum balance requirement updated.");
    }

    public async Task<bool> ValidateOwnershipAsync(int customerId, int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE CustomerId = @CustomerId AND AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        return (int)(await cmd.ExecuteScalarAsync() ?? 0) > 0;
    }

    public async Task<AccountResult> CalculateInterestAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT Balance, InterestRate, AccountType, Status, CustomerId, AccountNumber FROM Accounts WHERE AccountId = @AccountId", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        decimal balance = 0;
        decimal rate = 0;
        string? type = null;
        string? status = null;
        int customerId = 0;
        string? accNum = null;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                balance = reader.GetDecimal(0);
                rate = reader.IsDBNull(1) ? 0 : reader.GetDecimal(1);
                type = reader.GetString(2);
                status = reader.GetString(3);
                customerId = reader.GetInt32(4);
                accNum = reader.GetString(5);
            }
        }

        if (type == null) return new AccountResult(false, "Account not found.");
        if (status != "Active") return new AccountResult(false, "Account is not Active. Interest accrual is blocked.");
        if (rate <= 0) return new AccountResult(false, "This account is not eligible for interest calculations.");

        // Simple monthly interest: (Balance * Rate / 100) / 12
        var monthlyInterest = (balance * rate / 100) / 12;

        var transaction = conn.BeginTransaction();
        try
        {
            // Credit account
            var updateCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Amount", monthlyInterest);
            updateCmd.Parameters.AddWithValue("@AccountId", accountId);
            await updateCmd.ExecuteNonQueryAsync();

            // Record transaction
            var transNo = "INT-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logTrans = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, NULL, @AccountId, 'Deposit', @Amount, 'Success', 'Monthly Interest Accrual', SYSUTCDATETIME())", conn, transaction);
            logTrans.Parameters.AddWithValue("@TransNo", transNo);
            logTrans.Parameters.AddWithValue("@AccountId", accountId);
            logTrans.Parameters.AddWithValue("@Amount", monthlyInterest);
            await logTrans.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Send Notification
            if (customerId > 0 && accNum != null)
            {
                string last4 = accNum.Length >= 4 ? accNum.Substring(accNum.Length - 4) : "";
                string notifMsg = $"Monthly interest of ${monthlyInterest:N2} has been credited to your account ending in {last4}.";
                await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Transaction", notifMsg);
            }

            return new AccountResult(true, $"Interest calculated and credited successfully: {monthlyInterest} units.", Balance: balance + monthlyInterest);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new AccountResult(false, "Interest calculation failed: " + ex.Message);
        }
    }
}
