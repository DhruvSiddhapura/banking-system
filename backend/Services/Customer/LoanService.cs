using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record LoanResult(bool Success, string Message, int? LoanId = null);

public class LoanService
{
    private readonly DbConnection _db;

    public LoanService(DbConnection db)
    {
        _db = db;
    }

    public async Task<LoanResult> ApplyLoanAsync(int customerId, int branchId, decimal loanAmount, decimal interestRate, int tenureMonths, int disbursementAccountId)
    {
        if (loanAmount < 10000m)
        {
            return new LoanResult(false, "Minimum loan application amount is \u20B910,000.00.");
        }
        if (loanAmount > 5000000m)
        {
            return new LoanResult(false, "Maximum loan application cap is \u20B95,000,000.00 (\u20B950 Lakhs).");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Rule 15.8: Only an Active, KYC-Verified customer may apply for a loan
        var checkCust = new SqlCommand("SELECT KYCStatus, IsActive FROM Customers WHERE CustomerId = @CustomerId", conn);
        checkCust.Parameters.AddWithValue("@CustomerId", customerId);

        string? kycStatus = null;
        bool isCustActive = false;

        using (var reader = await checkCust.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                kycStatus = reader.GetString(0);
                isCustActive = reader.GetBoolean(1);
            }
        }

        if (kycStatus == null) return new LoanResult(false, "Customer not found.");
        if (!isCustActive) return new LoanResult(false, "Inactive customer cannot apply for a loan.");
        if (kycStatus != "Verified")
        {
            return new LoanResult(false, $"Customer KYC status is '{kycStatus}'. Only KYC-Verified customers can apply for a loan.");
        }

        // Rule: Limit to 5 active loans simultaneously
        var countCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE CustomerId = @CustomerId AND Status = 'Active'", conn);
        countCmd.Parameters.AddWithValue("@CustomerId", customerId);
        int activeCount = (int)(await countCmd.ExecuteScalarAsync() ?? 0);
        if (activeCount >= 5)
        {
            return new LoanResult(false, $"You cannot apply for a new loan because you already have {activeCount} active loans (maximum limit is 5).");
        }

        // Verify branch
        var checkBranch = new SqlCommand("SELECT COUNT(1) FROM Branches WHERE BranchId = @BranchId AND IsActive = 1", conn);
        checkBranch.Parameters.AddWithValue("@BranchId", branchId);
        if ((int)(await checkBranch.ExecuteScalarAsync() ?? 0) == 0)
        {
            return new LoanResult(false, "Active processing branch not found.");
        }

        // Create Loan (status defaults to 'Applied', RemainingBalance = LoanAmount)
        var cmd = new SqlCommand(
            "INSERT INTO Loans (CustomerId, BranchId, LoanAmount, InterestRate, TenureMonths, RemainingBalance, Status, AppliedDate, DisbursementAccountId) " +
            "VALUES (@CustomerId, @BranchId, @LoanAmount, @InterestRate, @Tenure, @LoanAmount, 'Applied', SYSUTCDATETIME(), @DisbursementAccountId); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@BranchId", branchId);
        cmd.Parameters.AddWithValue("@LoanAmount", loanAmount);
        cmd.Parameters.AddWithValue("@InterestRate", interestRate);
        cmd.Parameters.AddWithValue("@Tenure", tenureMonths);
        cmd.Parameters.AddWithValue("@DisbursementAccountId", disbursementAccountId == 0 ? (object)DBNull.Value : disbursementAccountId);

        var loanId = (int)await cmd.ExecuteScalarAsync()!;
        await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Loan", $"Your loan application for \u20B9{loanAmount:N2} has been submitted successfully.");
        
        // Notify Admins
        await ServiceManager.Notification.SendNotificationToAdminsAsync("LoanRequest", $"New Loan application of \u20B9{loanAmount:N2} submitted by Customer ID {customerId}.");

        return new LoanResult(true, "Loan application submitted successfully. Status: Applied.", loanId);
    }

    public async Task<LoanResult> ApproveLoanAsync(int loanId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Fetch loan details
        var getCmd = new SqlCommand("SELECT Status, CustomerId, LoanAmount, InterestRate, TenureMonths FROM Loans WHERE LoanId = @LoanId", conn);
        getCmd.Parameters.AddWithValue("@LoanId", loanId);

        string? currentStatus = null;
        int customerId = 0;
        decimal amount = 0;
        decimal rate = 0;
        int tenure = 0;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                currentStatus = reader.GetString(0);
                customerId = reader.GetInt32(1);
                amount = reader.GetDecimal(2);
                rate = reader.GetDecimal(3);
                tenure = reader.GetInt32(4);
            }
        }

        if (currentStatus == null) return new LoanResult(false, "Loan not found.");
        if (currentStatus != "Applied") return new LoanResult(false, $"Only loans with 'Applied' status can be approved. Current status: {currentStatus}.");

        // Rule: Limit to 5 active loans simultaneously
        var activeCountCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE CustomerId = @CustomerId AND Status = 'Active'", conn);
        activeCountCmd.Parameters.AddWithValue("@CustomerId", customerId);
        int activeCount = (int)(await activeCountCmd.ExecuteScalarAsync() ?? 0);
        if (activeCount >= 5)
        {
            return new LoanResult(false, $"Cannot approve loan: Customer already has {activeCount} active loans (maximum limit is 5).");
        }

        // Calculate simple interest EMI
        // EMI = (Principal + (Principal * Rate * (Tenure/12) / 100)) / Tenure
        var totalInterest = amount * rate * (tenure / 12.0m) / 100.0m;
        var totalRepayment = amount + totalInterest;
        var emiAmount = Math.Round(totalRepayment / tenure, 2);

        var transaction = conn.BeginTransaction();
        try
        {
            // Find customer's selected disbursement account from the loan record
            var getAccIdCmd = new SqlCommand("SELECT DisbursementAccountId FROM Loans WHERE LoanId = @LoanId", conn, transaction);
            getAccIdCmd.Parameters.AddWithValue("@LoanId", loanId);
            var selectedAccObj = await getAccIdCmd.ExecuteScalarAsync();
            
            int targetAccountId = 0;
            if (selectedAccObj != null && selectedAccObj != DBNull.Value)
            {
                targetAccountId = Convert.ToInt32(selectedAccObj);
            }
            else
            {
                // Fallback to the first active checking or savings account if no account was stored
                var accCmd = new SqlCommand(
                    "SELECT TOP 1 AccountId FROM Accounts " +
                    "WHERE CustomerId = @CustomerId AND Status = 'Active' AND AccountType IN ('Savings', 'Checking') " +
                    "ORDER BY AccountType DESC, OpenedDate ASC", conn, transaction);
                accCmd.Parameters.AddWithValue("@CustomerId", customerId);
                
                var accObj = await accCmd.ExecuteScalarAsync();
                if (accObj == null)
                {
                    return new LoanResult(false, "Cannot approve loan: customer has no active savings or checking account to disburse the funds.");
                }
                targetAccountId = Convert.ToInt32(accObj);
            }

            // Update status to Active and update RemainingBalance to include interest
            var updateCmd = new SqlCommand(
                "UPDATE Loans SET Status = 'Active', RemainingBalance = @Total, ApprovedDate = SYSUTCDATETIME() " +
                "WHERE LoanId = @LoanId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Total", totalRepayment);
            updateCmd.Parameters.AddWithValue("@LoanId", loanId);
            await updateCmd.ExecuteNonQueryAsync();

            // Credit principal to the customer's account
            var creditCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
            creditCmd.Parameters.AddWithValue("@Amount", amount);
            creditCmd.Parameters.AddWithValue("@AccountId", targetAccountId);
            await creditCmd.ExecuteNonQueryAsync();

            // Log deposit transaction (Disbursement)
            var transNo = "TXN-LN-DISB-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logTrans = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, NULL, @AccountId, 'Deposit', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logTrans.Parameters.AddWithValue("@TransNo", transNo);
            logTrans.Parameters.AddWithValue("@AccountId", targetAccountId);
            logTrans.Parameters.AddWithValue("@Amount", amount);
            logTrans.Parameters.AddWithValue("@Remarks", $"Loan Disbursement Credit (Loan ID: {loanId})");
            await logTrans.ExecuteNonQueryAsync();

            // Auto-Generate Loan EMI Schedule records
            for (int i = 1; i <= tenure; i++)
            {
                var dueDate = DateTime.UtcNow.AddMonths(i).Date;
                var emiCmd = new SqlCommand(
                    "INSERT INTO LoanEMISchedule (LoanId, EMINumber, DueDate, EMIAmount, Status) " +
                    "VALUES (@LoanId, @EMINumber, @DueDate, @EMIAmount, 'Pending')", conn, transaction);
                emiCmd.Parameters.AddWithValue("@LoanId", loanId);
                emiCmd.Parameters.AddWithValue("@EMINumber", i);
                emiCmd.Parameters.AddWithValue("@DueDate", dueDate);
                emiCmd.Parameters.AddWithValue("@EMIAmount", emiAmount);
                await emiCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            // Send notification to customer
            string notifMsg = $"Your loan of \u20B9{amount:N2} was approved and disbursed to your savings/checking account. Total repayment balance: \u20B9{totalRepayment:N2}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Loan", notifMsg);

            return new LoanResult(true, $"Loan approved. Principal of \u20B9{amount:N2} credited to account ID {targetAccountId}. Total repayment balance of \u20B9{totalRepayment:N2} active, {tenure} EMIs generated.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new LoanResult(false, "Failed to approve loan: " + ex.Message);
        }
    }

    public async Task<LoanResult> RejectLoanAsync(int loanId, string reason)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var getCmd = new SqlCommand("SELECT Status, CustomerId, LoanAmount FROM Loans WHERE LoanId = @LoanId", conn);
        getCmd.Parameters.AddWithValue("@LoanId", loanId);

        string? currentStatus = null;
        int customerId = 0;
        decimal loanAmount = 0;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                currentStatus = reader.GetString(0);
                customerId = reader.GetInt32(1);
                loanAmount = reader.GetDecimal(2);
            }
        }

        if (currentStatus == null) return new LoanResult(false, "Loan not found.");
        if (currentStatus != "Applied") return new LoanResult(false, $"Only loans with 'Applied' status can be rejected. Current status: {currentStatus}.");

        var cmd = new SqlCommand("UPDATE Loans SET Status = 'Rejected', RejectionReason = @Reason WHERE LoanId = @LoanId", conn);
        cmd.Parameters.AddWithValue("@Reason", reason);
        cmd.Parameters.AddWithValue("@LoanId", loanId);
        await cmd.ExecuteNonQueryAsync();

        // Send Notification
        string notifMsg = $"Your loan application for \u20B9{loanAmount:N2} was rejected by the admin. Reason: {reason}";
        await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Loan", notifMsg);

        return new LoanResult(true, "Loan application successfully rejected.");
    }

    public async Task<LoanResult> PayEmiAsync(int loanId, int accountId, decimal amount)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Get loan balance and verify status is Active
        var getCmd = new SqlCommand("SELECT Status, RemainingBalance, CustomerId FROM Loans WHERE LoanId = @LoanId", conn);
        getCmd.Parameters.AddWithValue("@LoanId", loanId);

        string? status = null;
        decimal remainingBalance = 0;
        int customerId = 0;

        using (var reader = await getCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                status = reader.GetString(0);
                remainingBalance = reader.GetDecimal(1);
                customerId = reader.GetInt32(2);
            }
        }

        if (status == null) return new LoanResult(false, "Loan not found.");
        if (status != "Active") return new LoanResult(false, $"Loan is not active. Status: {status}. EMI payments can only be processed on Active loans.");

        if (amount > remainingBalance)
        {
            return new LoanResult(false, $"Payment amount cannot exceed the remaining loan balance of \u20B9{remainingBalance:N2}.");
        }

        // 2. Verify account exists, is active, belongs to customer, and has enough balance
        var checkAccCmd = new SqlCommand("SELECT Balance, MinimumBalance, Status FROM Accounts WHERE AccountId = @AccId AND CustomerId = @CustomerId", conn);
        checkAccCmd.Parameters.AddWithValue("@AccId", accountId);
        checkAccCmd.Parameters.AddWithValue("@CustomerId", customerId);

        decimal balance = 0;
        decimal minBalance = 0;
        string? accStatus = null;

        using (var reader = await checkAccCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                balance = reader.GetDecimal(0);
                minBalance = reader.GetDecimal(1);
                accStatus = reader.GetString(2);
            }
            else
            {
                return new LoanResult(false, "Selected funding account not found or does not belong to this customer.");
            }
        }

        if (accStatus != "Active") return new LoanResult(false, "Funding account is not active.");
        if (balance - amount < minBalance)
        {
            return new LoanResult(false, $"Insufficient funds. Making this payment would drop the balance below the minimum limit of \u20B9{minBalance:N2}.");
        }

        // Fetch the oldest unpaid (Pending or Overdue) EMI
        var emiCmd = new SqlCommand(
            "SELECT TOP 1 EMIId, EMINumber, EMIAmount FROM LoanEMISchedule " +
            "WHERE LoanId = @LoanId AND Status IN ('Pending', 'Overdue') ORDER BY EMINumber ASC", conn);
        emiCmd.Parameters.AddWithValue("@LoanId", loanId);

        int emiId = 0;
        int emiNum = 0;
        decimal emiAmount = 0;

        using (var reader = await emiCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                emiId = reader.GetInt32(0);
                emiNum = reader.GetInt32(1);
                emiAmount = reader.GetDecimal(2);
            }
        }

        if (emiId == 0)
        {
            return new LoanResult(false, "No pending EMIs found for this loan.");
        }

        // Atomic Payment execution
        var transaction = conn.BeginTransaction();
        try
        {
            // Deduct from customer account
            var deductCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            deductCmd.Parameters.AddWithValue("@Amount", amount);
            deductCmd.Parameters.AddWithValue("@AccountId", accountId);
            await deductCmd.ExecuteNonQueryAsync();

            // Calculate new remaining balance
            var newBal = Math.Max(0, remainingBalance - amount);

            // Mark oldest pending EMI as paid, or mark all if the loan is fully closed
            if (newBal == 0)
            {
                var payAllCmd = new SqlCommand("UPDATE LoanEMISchedule SET Status = 'Paid', PaidDate = SYSUTCDATETIME() WHERE LoanId = @LoanId AND Status IN ('Pending', 'Overdue')", conn, transaction);
                payAllCmd.Parameters.AddWithValue("@LoanId", loanId);
                await payAllCmd.ExecuteNonQueryAsync();
            }
            else
            {
                var payCmd = new SqlCommand("UPDATE LoanEMISchedule SET Status = 'Paid', PaidDate = SYSUTCDATETIME() WHERE EMIId = @EmiId", conn, transaction);
                payCmd.Parameters.AddWithValue("@EmiId", emiId);
                await payCmd.ExecuteNonQueryAsync();
            }

            // Update remaining loan balance
            var updateLoanCmd = new SqlCommand(
                "UPDATE Loans SET RemainingBalance = @NewBal, " +
                "Status = CASE WHEN @NewBal = 0 THEN 'Closed' ELSE Status END, " +
                "ClosedDate = CASE WHEN @NewBal = 0 THEN SYSUTCDATETIME() ELSE ClosedDate END " +
                "WHERE LoanId = @LoanId", conn, transaction);
            updateLoanCmd.Parameters.AddWithValue("@NewBal", newBal);
            updateLoanCmd.Parameters.AddWithValue("@LoanId", loanId);
            await updateLoanCmd.ExecuteNonQueryAsync();

            // Log withdrawal transaction in funding account
            var transNo = "TXN-LN-PMT-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logTrans = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logTrans.Parameters.AddWithValue("@TransNo", transNo);
            logTrans.Parameters.AddWithValue("@AccountId", accountId);
            logTrans.Parameters.AddWithValue("@Amount", amount);
            logTrans.Parameters.AddWithValue("@Remarks", $"Loan EMI Payment (Loan ID: {loanId}, EMI #{emiNum})");
            await logTrans.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            string statusMsg = newBal == 0 
                ? "EMI Paid. The loan has been fully repaid and is now CLOSED." 
                : $"EMI #{emiNum} of amount {emiAmount} successfully paid. Remaining balance: {newBal}.";

            string notifMsg = newBal == 0
                ? "Your loan has been fully repaid and is now closed!"
                : $"EMI payment of \u20B9{amount:N2} was processed successfully for EMI #{emiNum}.";

            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Loan", notifMsg);

            return new LoanResult(true, statusMsg);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new LoanResult(false, "Failed to process EMI payment: " + ex.Message);
        }
    }

    public async Task<object?> GetLoanDetailsAsync(int loanId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT LoanId, CustomerId, BranchId, LoanAmount, InterestRate, TenureMonths, RemainingBalance, Status, RejectionReason, AppliedDate, ApprovedDate, ClosedDate " +
            "FROM Loans WHERE LoanId = @LoanId", conn);
        cmd.Parameters.AddWithValue("@LoanId", loanId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                LoanId = reader.GetInt32(0),
                CustomerId = reader.GetInt32(1),
                BranchId = reader.GetInt32(2),
                LoanAmount = reader.GetDecimal(3),
                InterestRate = reader.GetDecimal(4),
                TenureMonths = reader.GetInt32(5),
                RemainingBalance = reader.GetDecimal(6),
                Status = reader.GetString(7),
                RejectionReason = reader.IsDBNull(8) ? null : reader.GetString(8),
                AppliedDate = reader.GetDateTime(9),
                ApprovedDate = reader.IsDBNull(10) ? null : (DateTime?)reader.GetDateTime(10),
                ClosedDate = reader.IsDBNull(11) ? null : (DateTime?)reader.GetDateTime(11)
            };
        }
        return null;
    }

    public async Task<List<object>> ListLoanHistoryAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT LoanId, CustomerId, BranchId, LoanAmount, InterestRate, TenureMonths, RemainingBalance, Status, RejectionReason, AppliedDate, ApprovedDate, ClosedDate FROM Loans WHERE CustomerId = @CustId", conn);
        cmd.Parameters.AddWithValue("@CustId", customerId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    LoanId = reader.GetInt32(0),
                    CustomerId = reader.GetInt32(1),
                    BranchId = reader.GetInt32(2),
                    LoanAmount = reader.GetDecimal(3),
                    InterestRate = reader.GetDecimal(4),
                    TenureMonths = reader.GetInt32(5),
                    RemainingBalance = reader.GetDecimal(6),
                    Status = reader.GetString(7),
                    RejectionReason = reader.IsDBNull(8) ? null : reader.GetString(8),
                    AppliedDate = reader.GetDateTime(9),
                    ApprovedDate = reader.IsDBNull(10) ? null : (DateTime?)reader.GetDateTime(10),
                    ClosedDate = reader.IsDBNull(11) ? null : (DateTime?)reader.GetDateTime(11)
                });
            }
        }
        return list;
    }

    public async Task<List<object>> GetEmiScheduleAsync(int loanId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT EMIId, EMINumber, DueDate, EMIAmount, Status, PaidDate FROM LoanEMISchedule WHERE LoanId = @LoanId ORDER BY EMINumber ASC", conn);
        cmd.Parameters.AddWithValue("@LoanId", loanId);

        var schedule = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                schedule.Add(new
                {
                    EMIId = reader.GetInt32(0),
                    EMINumber = reader.GetInt32(1),
                    DueDate = reader.GetDateTime(2),
                    EMIAmount = reader.GetDecimal(3),
                    Status = reader.GetString(4),
                    PaidDate = reader.IsDBNull(5) ? null : (DateTime?)reader.GetDateTime(5)
                });
            }
        }
        return schedule;
    }
}
