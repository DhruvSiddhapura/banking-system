using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record FDResult(bool Success, string Message, int? FDId = null);

public class FDService
{
    private readonly DbConnection _db;

    public FDService(DbConnection db)
    {
        _db = db;
    }

    public async Task<FDResult> CreateFDAsync(int customerId, int fundingAccountId, int branchId, decimal principalAmount, decimal interestRate, int tenureMonths, bool autoRenewal = false)
    {
        if (principalAmount < 1000m)
        {
            return new FDResult(false, "Minimum deposit for a Fixed Deposit is \u20B91,000.00.");
        }
        if (principalAmount > 10000000m)
        {
            return new FDResult(false, "Maximum deposit cap for a Fixed Deposit is \u20B910,000,000.00 (\u20B91 Crore).");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Verify funding account details, ownership, branch and status
        var accCmd = new SqlCommand("SELECT CustomerId, Balance, Status, MinimumBalance, BranchId FROM Accounts WHERE AccountId = @AccId", conn);
        accCmd.Parameters.AddWithValue("@AccId", fundingAccountId);

        int ownerId = 0;
        decimal balance = 0;
        string? status = null;
        decimal minBal = 0;
        int accBranchId = 0;

        using (var reader = await accCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                ownerId = reader.GetInt32(0);
                balance = reader.GetDecimal(1);
                status = reader.GetString(2);
                minBal = reader.GetDecimal(3);
                accBranchId = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
            }
        }

        if (status == null) return new FDResult(false, "Funding account not found.");
        if (ownerId != customerId) return new FDResult(false, "Funding account does not belong to this customer.");
        if (status != "Active") return new FDResult(false, $"Funding account is not Active (Status: {status}).");

        // Balance Check
        if (balance < principalAmount)
        {
            return new FDResult(false, $"Insufficient funds in account. Available: \u20B9{balance:N2}. Required: \u20B9{principalAmount:N2}.");
        }

        if (balance - principalAmount < minBal)
        {
            return new FDResult(false, $"Creating FD would drop funding account balance below the required minimum of \u20B9{minBal:N2}.");
        }

        // 2. Validate branch (use passed branch, account's branch or fallback to active branch)
        int effectiveBranchId = branchId > 0 ? branchId : accBranchId;
        var checkBranch = new SqlCommand("SELECT COUNT(1) FROM Branches WHERE BranchId = @BranchId AND IsActive = 1", conn);
        checkBranch.Parameters.AddWithValue("@BranchId", effectiveBranchId);
        if ((int)(await checkBranch.ExecuteScalarAsync() ?? 0) == 0)
        {
            var getBranchCmd = new SqlCommand("SELECT TOP 1 BranchId FROM Branches WHERE IsActive = 1", conn);
            var res = await getBranchCmd.ExecuteScalarAsync();
            if (res != null && res != DBNull.Value)
            {
                effectiveBranchId = Convert.ToInt32(res);
            }
            else
            {
                return new FDResult(false, "No active branch found in the system.");
            }
        }

        // 3. Calculation (Rule 15.9)
        var totalInterest = principalAmount * interestRate * (tenureMonths / 12.0m) / 100.0m;
        var maturityAmount = Math.Round(principalAmount + totalInterest, 2);
        var maturityDate = DateTime.UtcNow.AddMonths(tenureMonths).Date;

        var transaction = conn.BeginTransaction();
        try
        {
            // Deduct funds from funding account
            var deductCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            deductCmd.Parameters.AddWithValue("@Amount", principalAmount);
            deductCmd.Parameters.AddWithValue("@AccountId", fundingAccountId);
            await deductCmd.ExecuteNonQueryAsync();

            // Log withdrawal transaction in sender account
            var transNo = "TXN-FD-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logTrans = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', 'Transfer to Fixed Deposit Account', SYSUTCDATETIME())", conn, transaction);
            logTrans.Parameters.AddWithValue("@TransNo", transNo);
            logTrans.Parameters.AddWithValue("@AccountId", fundingAccountId);
            logTrans.Parameters.AddWithValue("@Amount", principalAmount);
            await logTrans.ExecuteNonQueryAsync();

            // Insert FD
            var fdCmd = new SqlCommand(
                "INSERT INTO FixedDeposits (CustomerId, FundingAccountId, BranchId, PrincipalAmount, InterestRate, TenureMonths, MaturityAmount, MaturityDate, Status, AutoRenewal, CreatedAt) " +
                "VALUES (@CustomerId, @FundingAccountId, @BranchId, @PrincipalAmount, @InterestRate, @Tenure, @MaturityAmount, @MaturityDate, 'Active', @Auto, SYSUTCDATETIME()); " +
                "SELECT CAST(scope_identity() AS int);", conn, transaction);
            fdCmd.Parameters.AddWithValue("@CustomerId", customerId);
            fdCmd.Parameters.AddWithValue("@FundingAccountId", fundingAccountId);
            fdCmd.Parameters.AddWithValue("@BranchId", effectiveBranchId);
            fdCmd.Parameters.AddWithValue("@PrincipalAmount", principalAmount);
            fdCmd.Parameters.AddWithValue("@InterestRate", interestRate);
            fdCmd.Parameters.AddWithValue("@Tenure", tenureMonths);
            fdCmd.Parameters.AddWithValue("@MaturityAmount", maturityAmount);
            fdCmd.Parameters.AddWithValue("@MaturityDate", maturityDate);
            fdCmd.Parameters.AddWithValue("@Auto", autoRenewal ? 1 : 0);

            var fdId = (int)await fdCmd.ExecuteScalarAsync()!;
            await transaction.CommitAsync();

            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "FD", $"Your Fixed Deposit of \u20B9{principalAmount:N2} has been successfully created. Maturity Date: {maturityDate:yyyy-MM-dd}. Maturity Payout: \u20B9{maturityAmount:N2}.");

            return new FDResult(true, $"Fixed Deposit successfully created. Maturity Date: {maturityDate:yyyy-MM-dd}. Maturity Amount: \u20B9{maturityAmount:N2}.", fdId);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new FDResult(false, "FD creation failed: " + ex.Message);
        }
    }

    public async Task<object?> GetFDDetailsAsync(int fdId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT fd.FDId, fd.CustomerId, fd.FundingAccountId, fd.BranchId, fd.PrincipalAmount, fd.InterestRate, fd.TenureMonths, fd.MaturityAmount, fd.MaturityDate, fd.Status, fd.AutoRenewal, fd.CreatedAt, fd.ClosedDate, a.AccountNumber " +
            "FROM FixedDeposits fd LEFT JOIN Accounts a ON fd.FundingAccountId = a.AccountId WHERE fd.FDId = @FDId", conn);
        cmd.Parameters.AddWithValue("@FDId", fdId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                FDId = reader.GetInt32(0),
                CustomerId = reader.GetInt32(1),
                FundingAccountId = reader.GetInt32(2),
                BranchId = reader.GetInt32(3),
                PrincipalAmount = reader.GetDecimal(4),
                InterestRate = reader.GetDecimal(5),
                TenureMonths = reader.GetInt32(6),
                MaturityAmount = reader.GetDecimal(7),
                MaturityDate = reader.GetDateTime(8),
                Status = reader.GetString(9),
                AutoRenewal = reader.GetBoolean(10),
                CreatedAt = reader.GetDateTime(11),
                ClosedDate = reader.IsDBNull(12) ? null : (DateTime?)reader.GetDateTime(12),
                FundingAccountNumber = reader.IsDBNull(13) ? null : reader.GetString(13),
                AccountNumber = reader.IsDBNull(13) ? null : reader.GetString(13)
            };
        }
        return null;
    }

    public async Task<FDResult> CloseFDAsync(int fdId, int? destinationAccountId = null)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Fetch FD info
        var getCmd = new SqlCommand("SELECT Status, PrincipalAmount, MaturityAmount, MaturityDate, FundingAccountId, CustomerId, CreatedAt FROM FixedDeposits WHERE FDId = @FDId", conn);
        getCmd.Parameters.AddWithValue("@FDId", fdId);

        string? status = null;
        decimal principal = 0;
        decimal maturityAmount = 0;
        DateTime maturityDate = DateTime.MinValue;
        int fundingAccountId = 0;
        int customerId = 0;
        DateTime createdAt = DateTime.MinValue;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                status = reader.GetString(0);
                principal = reader.GetDecimal(1);
                maturityAmount = reader.GetDecimal(2);
                maturityDate = reader.GetDateTime(3);
                fundingAccountId = reader.GetInt32(4);
                customerId = reader.GetInt32(5);
                createdAt = reader.GetDateTime(6);
            }
        }

        if (status == null) return new FDResult(false, "Fixed Deposit not found.");
        if (status != "Active") return new FDResult(false, $"Fixed Deposit is not Active. Status: {status}.");

        // Calculate Current Maturity Value:
        // Same day of opening: stays as entered principal amount.
        // On or after maturity date: full maturity amount.
        // In between: principal + accrued interest.
        decimal payoutAmount = principal;
        var totalDays = (maturityDate.Date - createdAt.Date).TotalDays;
        var elapsedDays = (DateTime.UtcNow.Date - createdAt.Date).TotalDays;

        if (elapsedDays <= 0)
        {
            payoutAmount = principal;
        }
        else if (DateTime.UtcNow.Date >= maturityDate.Date || elapsedDays >= totalDays)
        {
            payoutAmount = maturityAmount;
        }
        else if (totalDays > 0)
        {
            decimal totalInterest = maturityAmount - principal;
            decimal accruedInterest = Math.Round(totalInterest * (decimal)(elapsedDays / totalDays), 2);
            payoutAmount = principal + accruedInterest;
        }

        // Target payout destination account (selected account or original funding account)
        int targetAccountId = (destinationAccountId.HasValue && destinationAccountId.Value > 0) 
            ? destinationAccountId.Value 
            : fundingAccountId;

        if (targetAccountId <= 0)
        {
            var findAccCmd = new SqlCommand("SELECT TOP 1 AccountId FROM Accounts WHERE CustomerId = @CustId AND AccountType != 'Fixed Deposit' AND Status = 'Active' ORDER BY AccountId ASC", conn);
            findAccCmd.Parameters.AddWithValue("@CustId", customerId);
            var accRes = await findAccCmd.ExecuteScalarAsync();
            if (accRes != null && accRes != DBNull.Value)
            {
                targetAccountId = Convert.ToInt32(accRes);
            }
        }

        var transaction = conn.BeginTransaction();
        try
        {
            // Close FD
            var updateCmd = new SqlCommand("UPDATE FixedDeposits SET Status = 'Closed', ClosedDate = SYSUTCDATETIME() WHERE FDId = @FDId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@FDId", fdId);
            await updateCmd.ExecuteNonQueryAsync();

            // Payout current maturity amount to destination account
            if (targetAccountId > 0 && payoutAmount > 0)
            {
                var payoutCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
                payoutCmd.Parameters.AddWithValue("@Amount", payoutAmount);
                payoutCmd.Parameters.AddWithValue("@AccountId", targetAccountId);
                await payoutCmd.ExecuteNonQueryAsync();

                // Log deposit transaction in destination account
                var transNo = "TXN-FD-PAY-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                var logTrans = new SqlCommand(
                    "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                    "VALUES (@TransNo, NULL, @AccountId, 'Deposit', @Amount, 'Success', 'Fixed Deposit Closure Payout Settlement', SYSUTCDATETIME())", conn, transaction);
                logTrans.Parameters.AddWithValue("@TransNo", transNo);
                logTrans.Parameters.AddWithValue("@AccountId", targetAccountId);
                logTrans.Parameters.AddWithValue("@Amount", payoutAmount);
                await logTrans.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            string msg = $"Fixed Deposit successfully closed. Current maturity payout of \u20B9{payoutAmount:N2} credited to your selected account.";
            string notifMsg = $"Your Fixed Deposit (FD-{fdId.ToString().PadLeft(6, '0')}) has been closed. The current maturity payout of \u20B9{payoutAmount:N2} has been credited to your account.";

            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "FD", notifMsg);

            return new FDResult(true, msg);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new FDResult(false, "FD closure failed: " + ex.Message);
        }
    }

    public async Task<List<object>> ListCustomerFDsAsync(int customerId)
    {
        await ProcessAllMaturedFDsAsync();

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT fd.FDId, fd.FundingAccountId, fd.BranchId, fd.PrincipalAmount, fd.InterestRate, fd.TenureMonths, fd.MaturityAmount, fd.MaturityDate, fd.Status, fd.AutoRenewal, fd.CreatedAt, fd.ClosedDate, a.AccountNumber " +
            "FROM FixedDeposits fd LEFT JOIN Accounts a ON fd.FundingAccountId = a.AccountId " +
            "WHERE fd.CustomerId = @CustomerId ORDER BY fd.CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    FDId = reader.GetInt32(0),
                    FundingAccountId = reader.GetInt32(1),
                    BranchId = reader.GetInt32(2),
                    PrincipalAmount = reader.GetDecimal(3),
                    InterestRate = reader.GetDecimal(4),
                    TenureMonths = reader.GetInt32(5),
                    MaturityAmount = reader.GetDecimal(6),
                    MaturityDate = reader.GetDateTime(7),
                    Status = reader.GetString(8),
                    AutoRenewal = reader.GetBoolean(9),
                    CreatedAt = reader.GetDateTime(10),
                    ClosedDate = reader.IsDBNull(11) ? null : (DateTime?)reader.GetDateTime(11),
                    FundingAccountNumber = reader.IsDBNull(12) ? null : reader.GetString(12),
                    AccountNumber = reader.IsDBNull(12) ? null : reader.GetString(12)
                });
            }
        }
        return list;
    }

    public async Task<FDResult> ToggleAutoRenewalAsync(int fdId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Fetch current AutoRenewal value
        var getCmd = new SqlCommand("SELECT AutoRenewal, Status FROM FixedDeposits WHERE FDId = @FDId", conn);
        getCmd.Parameters.AddWithValue("@FDId", fdId);

        bool currentAuto = false;
        string? status = null;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                currentAuto = reader.GetBoolean(0);
                status = reader.GetString(1);
            }
        }

        if (status == null) return new FDResult(false, "Fixed Deposit not found.");
        if (status != "Active") return new FDResult(false, "Can only toggle Auto-Renewal on Active deposits.");

        // 2. Toggle value
        var updateCmd = new SqlCommand("UPDATE FixedDeposits SET AutoRenewal = @Val WHERE FDId = @FDId", conn);
        updateCmd.Parameters.AddWithValue("@Val", !currentAuto ? 1 : 0);
        updateCmd.Parameters.AddWithValue("@FDId", fdId);
        await updateCmd.ExecuteNonQueryAsync();

        return new FDResult(true, $"Auto-Renewal has been successfully {(!currentAuto ? "Enabled" : "Disabled")}.");
    }

    public async Task<FDResult> RenewFDAsync(int fdId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var getCmd = new SqlCommand("SELECT CustomerId, FundingAccountId, PrincipalAmount, InterestRate, TenureMonths, MaturityAmount, Status FROM FixedDeposits WHERE FDId = @FDId", conn);
        getCmd.Parameters.AddWithValue("@FDId", fdId);

        int customerId = 0;
        int fundingAccountId = 0;
        decimal principal = 0;
        decimal rate = 0;
        int tenure = 0;
        decimal maturityAmount = 0;
        string? status = null;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                customerId = reader.GetInt32(0);
                fundingAccountId = reader.GetInt32(1);
                principal = reader.GetDecimal(2);
                rate = reader.GetDecimal(3);
                tenure = reader.GetInt32(4);
                maturityAmount = reader.GetDecimal(5);
                status = reader.GetString(6);
            }
        }

        if (status == null) return new FDResult(false, "Fixed Deposit not found.");
        if (status == "Closed") return new FDResult(false, "Cannot renew an already closed Fixed Deposit.");

        var newPrincipal = maturityAmount > 0 ? maturityAmount : principal;
        var totalInterest = newPrincipal * rate * (tenure / 12.0m) / 100.0m;
        var newMaturityAmount = Math.Round(newPrincipal + totalInterest, 2);
        var newMaturityDate = DateTime.UtcNow.AddMonths(tenure).Date;

        var transaction = conn.BeginTransaction();
        try
        {
            var renewCmd = new SqlCommand(
                "UPDATE FixedDeposits SET PrincipalAmount = @NewPrincipal, MaturityAmount = @NewMaturityAmount, " +
                "MaturityDate = @NewMaturityDate, Status = 'Active', CreatedAt = SYSUTCDATETIME(), ClosedDate = NULL WHERE FDId = @FDId", conn, transaction);
            renewCmd.Parameters.AddWithValue("@NewPrincipal", newPrincipal);
            renewCmd.Parameters.AddWithValue("@NewMaturityAmount", newMaturityAmount);
            renewCmd.Parameters.AddWithValue("@NewMaturityDate", newMaturityDate);
            renewCmd.Parameters.AddWithValue("@FDId", fdId);
            await renewCmd.ExecuteNonQueryAsync();

            var transNo = "TXN-FD-RNW-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logTrans = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', 'Fixed Deposit Reinvestment Rollover', SYSUTCDATETIME())", conn, transaction);
            logTrans.Parameters.AddWithValue("@TransNo", transNo);
            logTrans.Parameters.AddWithValue("@AccountId", fundingAccountId);
            logTrans.Parameters.AddWithValue("@Amount", newPrincipal);
            await logTrans.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            string notifMsg = $"Your Fixed Deposit (FD-{fdId}) has been successfully renewed. New principal: \u20B9{newPrincipal:N2}. Maturity Date: {newMaturityDate:yyyy-MM-dd}. Maturity Payout: \u20B9{newMaturityAmount:N2}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "FD", notifMsg);

            return new FDResult(true, $"Fixed Deposit renewed successfully. New principal: \u20B9{newPrincipal:N2}. Maturity Date: {newMaturityDate:yyyy-MM-dd}.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new FDResult(false, "FD renewal failed: " + ex.Message);
        }
    }

    public async Task ProcessAllMaturedFDsAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Find active deposits in the system past their maturity date
        var checkCmd = new SqlCommand(
            "SELECT FDId, CustomerId, FundingAccountId, PrincipalAmount, InterestRate, TenureMonths, MaturityAmount, AutoRenewal " +
            "FROM FixedDeposits WHERE Status = 'Active' AND MaturityDate <= SYSUTCDATETIME()", conn);

        var maturedList = new List<MaturedFDInfo>();
        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                maturedList.Add(new MaturedFDInfo
                {
                    FDId = reader.GetInt32(0),
                    CustomerId = reader.GetInt32(1),
                    FundingAccountId = reader.GetInt32(2),
                    PrincipalAmount = reader.GetDecimal(3),
                    InterestRate = reader.GetDecimal(4),
                    TenureMonths = reader.GetInt32(5),
                    MaturityAmount = reader.GetDecimal(6),
                    AutoRenewal = reader.GetBoolean(7)
                });
            }
        }

        foreach (var fd in maturedList)
        {
            var transaction = conn.BeginTransaction();
            try
            {
                if (!fd.AutoRenewal)
                {
                    // Case A: Payout & Close
                    var updateCmd = new SqlCommand("UPDATE FixedDeposits SET Status = 'Closed', ClosedDate = SYSUTCDATETIME() WHERE FDId = @FDId", conn, transaction);
                    updateCmd.Parameters.AddWithValue("@FDId", fd.FDId);
                    await updateCmd.ExecuteNonQueryAsync();

                    // Credit to savings/checking funding account
                    var payoutCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
                    payoutCmd.Parameters.AddWithValue("@Amount", fd.MaturityAmount);
                    payoutCmd.Parameters.AddWithValue("@AccountId", fd.FundingAccountId);
                    await payoutCmd.ExecuteNonQueryAsync();

                    // Log deposit transaction in funding account
                    var transNo = "TXN-FD-MAT-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                    var logTrans = new SqlCommand(
                        "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                        "VALUES (@TransNo, NULL, @AccountId, 'Deposit', @Amount, 'Success', 'Fixed Deposit Maturity Payout Settlement', SYSUTCDATETIME())", conn, transaction);
                    logTrans.Parameters.AddWithValue("@TransNo", transNo);
                    logTrans.Parameters.AddWithValue("@AccountId", fd.FundingAccountId);
                    logTrans.Parameters.AddWithValue("@Amount", fd.MaturityAmount);
                    await logTrans.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    // Send Notification
                    string notifMsg = $"Your Fixed Deposit of \u20B9{fd.PrincipalAmount:N2} has matured. The payout of \u20B9{fd.MaturityAmount:N2} has been credited to your funding account.";
                    await ServiceManager.Notification.SendNotificationToCustomerAsync(fd.CustomerId, "FD", notifMsg);
                }
                else
                {
                    // Case B: Auto-Renew Rollover (Entire Maturity Amount is rolled over as new principal)
                    var newPrincipal = fd.MaturityAmount;
                    var totalInterest = newPrincipal * fd.InterestRate * (fd.TenureMonths / 12.0m) / 100.0m;
                    var newMaturityAmount = Math.Round(newPrincipal + totalInterest, 2);
                    var newMaturityDate = DateTime.UtcNow.AddMonths(fd.TenureMonths).Date;

                    var renewCmd = new SqlCommand(
                        "UPDATE FixedDeposits SET PrincipalAmount = @NewPrincipal, MaturityAmount = @NewMaturityAmount, " +
                        "MaturityDate = @NewMaturityDate, CreatedAt = SYSUTCDATETIME() WHERE FDId = @FDId", conn, transaction);
                    renewCmd.Parameters.AddWithValue("@NewPrincipal", newPrincipal);
                    renewCmd.Parameters.AddWithValue("@NewMaturityAmount", newMaturityAmount);
                    renewCmd.Parameters.AddWithValue("@NewMaturityDate", newMaturityDate);
                    renewCmd.Parameters.AddWithValue("@FDId", fd.FDId);
                    await renewCmd.ExecuteNonQueryAsync();

                    // Log rollover withdrawal and reinvestment transaction
                    var transNo = "TXN-FD-RNW-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                    var logTrans = new SqlCommand(
                        "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                        "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', 'Fixed Deposit Auto-Renewal Rollover', SYSUTCDATETIME())", conn, transaction);
                    logTrans.Parameters.AddWithValue("@TransNo", transNo);
                    logTrans.Parameters.AddWithValue("@AccountId", fd.FundingAccountId);
                    logTrans.Parameters.AddWithValue("@Amount", newPrincipal);
                    await logTrans.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    // Send Notification
                    string notifMsg = $"Your Fixed Deposit (FD-{fd.FDId}) has matured and was automatically renewed. New principal: \u20B9{newPrincipal:N2}. Maturity Date: {newMaturityDate:yyyy-MM-dd}.";
                    await ServiceManager.Notification.SendNotificationToCustomerAsync(fd.CustomerId, "FD", notifMsg);
                }
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }

    private class MaturedFDInfo
    {
        public int FDId { get; set; }
        public int CustomerId { get; set; }
        public int FundingAccountId { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MaturityAmount { get; set; }
        public bool AutoRenewal { get; set; }
    }
}
