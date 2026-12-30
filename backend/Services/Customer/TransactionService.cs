using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record TransactionResult(bool Success, string Message, string? TransactionNumber = null, decimal? NewBalance = null);

public class TransactionService
{
    private readonly DbConnection _db;

    public TransactionService(DbConnection db)
    {
        _db = db;
    }

    public async Task<TransactionResult> DepositAsync(int accountId, decimal amount, string? remarks)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Check account exists and is Active (Rule 15.4 / 15.16)
        var checkCmd = new SqlCommand("SELECT Status, AccountType FROM Accounts WHERE AccountId = @AccountId", conn);
        checkCmd.Parameters.AddWithValue("@AccountId", accountId);
        string? status = null;
        string? accountType = null;
        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                status = reader.GetString(0);
                accountType = reader.GetString(1);
            }
        }

        if (status == null) return new TransactionResult(false, "Account not found.");
        if (status != "Active") return new TransactionResult(false, $"Account is not active (Status: {status}). Deposit blocked.");

        decimal dailyDepositLimit = (accountType == "Checking" || accountType == "Current") ? 250000.00m : 100000.00m;

        var depositLimitCmd = new SqlCommand(
            "SELECT COALESCE(SUM(Amount), 0) FROM Transactions " +
            "WHERE ToAccountId = @AccountId AND TransactionType = 'Deposit' AND Status = 'Success' " +
            "AND CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        depositLimitCmd.Parameters.AddWithValue("@AccountId", accountId);
        var totalDepositedToday = (decimal)(await depositLimitCmd.ExecuteScalarAsync() ?? 0.00m);

        if (totalDepositedToday + amount > dailyDepositLimit)
        {
            return new TransactionResult(false, $"Daily deposit limit exceeded. Max daily deposit is \u20B9{dailyDepositLimit:N2}. Remaining limit for today is \u20B9{Math.Max(0, dailyDepositLimit - totalDepositedToday):N2}.");
        }

        var transNo = "TXN-DEP-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        var transaction = conn.BeginTransaction();
        try
        {
            // Update Balance
            var updateCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Amount", amount);
            updateCmd.Parameters.AddWithValue("@AccountId", accountId);
            await updateCmd.ExecuteNonQueryAsync();

            // Insert Transaction record
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, NULL, @AccountId, 'Deposit', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@AccountId", accountId);
            logCmd.Parameters.AddWithValue("@Amount", amount);
            logCmd.Parameters.AddWithValue("@Remarks", (object?)remarks ?? DBNull.Value);
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            var balCmd = new SqlCommand("SELECT Balance FROM Accounts WHERE AccountId = @AccountId", conn);
            balCmd.Parameters.AddWithValue("@AccountId", accountId);
            var newBal = (decimal)await balCmd.ExecuteScalarAsync()!;

            await ServiceManager.Notification.SendNotificationToAccountAsync(
                accountId, 
                "Transaction", 
                $"A deposit of \u20B9{amount:N2} has been credited to your account. Transaction No: {transNo}."
            );

            _ = ServiceManager.Audit.LogAuditAsync(null, "Transaction", "Deposit", "Account", accountId.ToString(), "Success", $"Deposited \u20B9{amount:N2}. TransNo: {transNo}");

            return new TransactionResult(true, "Deposit successful.", transNo, newBal);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new TransactionResult(false, "Deposit failed: " + ex.Message);
        }
    }

    public async Task<TransactionResult> WithdrawAsync(int accountId, decimal amount, string? remarks)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get account info for checks
        var checkCmd = new SqlCommand("SELECT Balance, MinimumBalance, Status, AccountType FROM Accounts WHERE AccountId = @AccountId", conn);
        checkCmd.Parameters.AddWithValue("@AccountId", accountId);

        decimal balance = 0;
        decimal minBalance = 0;
        string? status = null;
        string? accountType = null;

        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                balance = reader.GetDecimal(0);
                minBalance = reader.GetDecimal(1);
                status = reader.GetString(2);
                accountType = reader.GetString(3);
            }
        }

        if (status == null) return new TransactionResult(false, "Account not found.");
        
        // Rule 15.4 / 15.16: Locked, Frozen, or Closed accounts block all debits
        if (status != "Active")
        {
            return new TransactionResult(false, $"Account is not active (Status: {status}). Withdrawal blocked.");
        }

        // Rule 15.6: Balance check
        if (balance < amount)
        {
            return new TransactionResult(false, $"Insufficient funds. Available: {balance}.");
        }

        // Rule 15.4 / 15.6: Minimum balance check
        if (balance - amount < minBalance)
        {
            return new TransactionResult(false, $"Withdrawal rejected. The operation would drop the balance below the required minimum balance of {minBalance}.");
        }

        // Rule 15.6: Daily Withdrawal Limit (Savings: \u20B91,00,000, Current/Checking: \u20B92,50,000)
        var limitCheckCmd = new SqlCommand(
            "SELECT COALESCE(SUM(Amount), 0) FROM Transactions " +
            "WHERE FromAccountId = @AccountId AND TransactionType = 'Withdraw' AND Status = 'Success' " +
            "AND CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        limitCheckCmd.Parameters.AddWithValue("@AccountId", accountId);
        var totalWithdrawnToday = (decimal)(await limitCheckCmd.ExecuteScalarAsync() ?? 0.00m);

        decimal dailyLimit = (accountType == "Checking" || accountType == "Current") ? 250000.00m : 100000.00m;
        if (totalWithdrawnToday + amount > dailyLimit)
        {
            return new TransactionResult(false, $"Daily withdrawal limit exceeded. Max daily withdrawal is \u20B9{dailyLimit:N2}. Remaining limit for today is \u20B9{Math.Max(0, dailyLimit - totalWithdrawnToday):N2}.");
        }

        var transNo = "TXN-WTH-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        var transaction = conn.BeginTransaction();
        try
        {
            // Update Balance
            var updateCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Amount", amount);
            updateCmd.Parameters.AddWithValue("@AccountId", accountId);
            await updateCmd.ExecuteNonQueryAsync();

            // Insert Transaction
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@AccountId", accountId);
            logCmd.Parameters.AddWithValue("@Amount", amount);
            logCmd.Parameters.AddWithValue("@Remarks", (object?)remarks ?? DBNull.Value);
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            await ServiceManager.Notification.SendNotificationToAccountAsync(
                accountId, 
                "Transaction", 
                $"A withdrawal of \u20B9{amount:N2} was processed from your account. Transaction No: {transNo}."
            );

            _ = ServiceManager.Audit.LogAuditAsync(null, "Transaction", "Withdraw", "Account", accountId.ToString(), "Success", $"Withdrew \u20B9{amount:N2}. TransNo: {transNo}");

            return new TransactionResult(true, "Withdrawal successful.", transNo, balance - amount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new TransactionResult(false, "Withdrawal failed: " + ex.Message);
        }
    }

    public async Task<TransactionResult> TransferAsync(int fromAccountId, int toAccountId, decimal amount, string? remarks)
    {
        if (fromAccountId == toAccountId)
        {
            return new TransactionResult(false, "Sender and receiver accounts must be different.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Validate Sender Account
        var senderCmd = new SqlCommand("SELECT Balance, MinimumBalance, Status, AccountType FROM Accounts WHERE AccountId = @AccountId", conn);
        senderCmd.Parameters.AddWithValue("@AccountId", fromAccountId);

        decimal fromBalance = 0;
        decimal fromMinBalance = 0;
        string? fromStatus = null;
        string? fromAccountType = null;

        using (var reader = await senderCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                fromBalance = reader.GetDecimal(0);
                fromMinBalance = reader.GetDecimal(1);
                fromStatus = reader.GetString(2);
                fromAccountType = reader.GetString(3);
            }
        }

        if (fromStatus == null) return new TransactionResult(false, "Sender account not found.");
        if (fromStatus != "Active") return new TransactionResult(false, $"Sender account is not active (Status: {fromStatus}). Transfer blocked.");

        // 2. Validate Receiver Account
        var receiverCmd = new SqlCommand("SELECT Status FROM Accounts WHERE AccountId = @AccountId", conn);
        receiverCmd.Parameters.AddWithValue("@AccountId", toAccountId);
        var toStatus = await receiverCmd.ExecuteScalarAsync() as string;

        if (toStatus == null) return new TransactionResult(false, "Receiver account not found.");
        if (toStatus != "Active") return new TransactionResult(false, $"Receiver account is not active (Status: {toStatus}). Transfer blocked.");

        // 3. Balance checks
        if (fromBalance < amount) return new TransactionResult(false, "Insufficient funds.");
        if (fromBalance - amount < fromMinBalance)
        {
            return new TransactionResult(false, $"Transfer rejected. The operation would drop the sender balance below the required minimum balance of {fromMinBalance}.");
        }

        // 4. Daily limit check (Savings: \u20B950k, Checking: \u20B9500k)
        var limitCmd = new SqlCommand(
            "SELECT COALESCE(SUM(Amount), 0) FROM Transactions " +
            "WHERE FromAccountId = @FromId AND TransactionType = 'Transfer' AND Status = 'Success' " +
            "AND CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        limitCmd.Parameters.AddWithValue("@FromId", fromAccountId);
        var totalTransferredToday = (decimal)(await limitCmd.ExecuteScalarAsync() ?? 0.00m);

        decimal dailyLimit = fromAccountType == "Checking" ? 500000.00m : 50000.00m;
        if (totalTransferredToday + amount > dailyLimit)
        {
            return new TransactionResult(false, $"Daily transfer limit exceeded. Remaining limit for today is {dailyLimit - totalTransferredToday}.");
        }

        var transNo = "TXN-TRF-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        // 5. Execute Atomic Debit + Credit (Rule 15.6 & 15.16)
        var transaction = conn.BeginTransaction();
        try
        {
            // Debit sender
            var debitCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            debitCmd.Parameters.AddWithValue("@Amount", amount);
            debitCmd.Parameters.AddWithValue("@AccountId", fromAccountId);
            await debitCmd.ExecuteNonQueryAsync();

            // Credit receiver
            var creditCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
            creditCmd.Parameters.AddWithValue("@Amount", amount);
            creditCmd.Parameters.AddWithValue("@AccountId", toAccountId);
            await creditCmd.ExecuteNonQueryAsync();

            // Record transaction
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @FromId, @ToId, 'Transfer', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@FromId", fromAccountId);
            logCmd.Parameters.AddWithValue("@ToId", toAccountId);
            logCmd.Parameters.AddWithValue("@Amount", amount);
            logCmd.Parameters.AddWithValue("@Remarks", (object?)remarks ?? DBNull.Value);
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Sender Notification
            await ServiceManager.Notification.SendNotificationToAccountAsync(
                fromAccountId, 
                "Transfer", 
                $"You have successfully sent \u20B9{amount:N2} to Account ID {toAccountId}. Transaction No: {transNo}."
            );

            // Receiver Notification
            await ServiceManager.Notification.SendNotificationToAccountAsync(
                toAccountId, 
                "Transfer", 
                $"You have received \u20B9{amount:N2} from Account ID {fromAccountId}. Transaction No: {transNo}."
            );

            _ = ServiceManager.Audit.LogAuditAsync(null, "Transaction", "Transfer", "Account", fromAccountId.ToString(), "Success", $"Transferred \u20B9{amount:N2} from Account #{fromAccountId} to Account #{toAccountId}. TransNo: {transNo}");

            return new TransactionResult(true, "Transfer completed successfully.", transNo, fromBalance - amount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new TransactionResult(false, "Transfer failed: " + ex.Message);
        }
    }

    public async Task<object?> GetTransactionDetailsAsync(int transactionId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT TransactionId, TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt " +
            "FROM Transactions WHERE TransactionId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", transactionId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                TransactionId = reader.GetInt64(0),
                TransactionNumber = reader.GetString(1),
                FromAccountId = reader.IsDBNull(2) ? null : (int?)reader.GetInt32(2),
                ToAccountId = reader.IsDBNull(3) ? null : (int?)reader.GetInt32(3),
                TransactionType = reader.GetString(4),
                Amount = reader.GetDecimal(5),
                Status = reader.GetString(6),
                Remarks = reader.IsDBNull(7) ? null : reader.GetString(7),
                CreatedAt = reader.GetDateTime(8)
            };
        }
        return null;
    }

    public async Task<List<object>> GetTransactionHistoryAsync(int accountId, string? type, DateTime? fromDate, DateTime? toDate)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var sql = "SELECT TransactionId, TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt " +
                  "FROM Transactions WHERE (FromAccountId = @AccId OR ToAccountId = @AccId)";

        if (!string.IsNullOrEmpty(type))
        {
            sql += " AND TransactionType = @Type";
        }
        if (fromDate.HasValue)
        {
            sql += " AND CreatedAt >= @FromDate";
        }
        if (toDate.HasValue)
        {
            sql += " AND CreatedAt <= @ToDate";
        }

        sql += " ORDER BY CreatedAt DESC";

        var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@AccId", accountId);
        
        if (!string.IsNullOrEmpty(type)) cmd.Parameters.AddWithValue("@Type", type);
        if (fromDate.HasValue) cmd.Parameters.AddWithValue("@FromDate", fromDate.Value);
        if (toDate.HasValue) cmd.Parameters.AddWithValue("@ToDate", toDate.Value);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    TransactionId = reader.GetInt64(0),
                    TransactionNumber = reader.GetString(1),
                    FromAccountId = reader.IsDBNull(2) ? null : (int?)reader.GetInt32(2),
                    ToAccountId = reader.IsDBNull(3) ? null : (int?)reader.GetInt32(3),
                    TransactionType = reader.GetString(4),
                    Amount = reader.GetDecimal(5),
                    Status = reader.GetString(6),
                    Remarks = reader.IsDBNull(7) ? null : reader.GetString(7),
                    CreatedAt = reader.GetDateTime(8)
                });
            }
        }
        return list;
    }

    public async Task<List<object>> GetMiniStatementAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT TOP 5 TransactionNumber, TransactionType, Amount, Status, CreatedAt " +
            "FROM Transactions WHERE FromAccountId = @Id OR ToAccountId = @Id ORDER BY CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@Id", accountId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    TransactionNumber = reader.GetString(0),
                    TransactionType = reader.GetString(1),
                    Amount = reader.GetDecimal(2),
                    Status = reader.GetString(3),
                    CreatedAt = reader.GetDateTime(4)
                });
            }
        }
        return list;
    }

    public async Task<TransactionResult> ReverseTransactionAsync(long transactionId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Find transaction
        var query = "SELECT TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status FROM Transactions WHERE TransactionId = @Id";
        var cmd = new SqlCommand(query, conn);
        cmd.Parameters.AddWithValue("@Id", transactionId);

        string? transNo = null;
        int? fromAcc = null;
        int? toAcc = null;
        string? type = null;
        decimal amount = 0;
        string? status = null;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                transNo = reader.GetString(0);
                fromAcc = reader.IsDBNull(1) ? null : (int?)reader.GetInt32(1);
                toAcc = reader.IsDBNull(2) ? null : (int?)reader.GetInt32(2);
                type = reader.GetString(3);
                amount = reader.GetDecimal(4);
                status = reader.GetString(5);
            }
        }

        if (transNo == null) return new TransactionResult(false, "Transaction not found.");
        if (status != "Success") return new TransactionResult(false, "Only successful transactions can be reversed.");
        if (type == "Deposit" || type == "Withdraw")
        {
            return new TransactionResult(false, "Reversals are only supported for transfers.");
        }

        var reverseTransNo = "REV-" + transNo;

        // Perform atomic reversal
        var transaction = conn.BeginTransaction();
        try
        {
            // Credit original sender (fromAcc)
            var creditSender = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @AccountId", conn, transaction);
            creditSender.Parameters.AddWithValue("@Amount", amount);
            creditSender.Parameters.AddWithValue("@AccountId", fromAcc!.Value);
            await creditSender.ExecuteNonQueryAsync();

            // Debit original receiver (toAcc)
            // Note: This could cause negative balance if receiver spent it, but standard bank reversal enforces ledger debit anyway
            var debitReceiver = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            debitReceiver.Parameters.AddWithValue("@Amount", amount);
            debitReceiver.Parameters.AddWithValue("@AccountId", toAcc!.Value);
            await debitReceiver.ExecuteNonQueryAsync();

            // Log reversal
            var logReverse = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, ReversedTransactionId, CreatedAt) " +
                "VALUES (@RevTransNo, @ToId, @FromId, 'Transfer', @Amount, 'Reversed', 'Transaction Reversal', @OrigId, SYSUTCDATETIME())", conn, transaction);
            logReverse.Parameters.AddWithValue("@RevTransNo", reverseTransNo);
            logReverse.Parameters.AddWithValue("@ToId", toAcc.Value);
            logReverse.Parameters.AddWithValue("@FromId", fromAcc.Value);
            logReverse.Parameters.AddWithValue("@Amount", amount);
            logReverse.Parameters.AddWithValue("@OrigId", transactionId);
            await logReverse.ExecuteNonQueryAsync();

            // Update original status to Reversed
            var updateOrig = new SqlCommand("UPDATE Transactions SET Status = 'Reversed' WHERE TransactionId = @Id", conn, transaction);
            updateOrig.Parameters.AddWithValue("@Id", transactionId);
            await updateOrig.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return new TransactionResult(true, "Transaction successfully reversed.", reverseTransNo);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new TransactionResult(false, "Reversal failed: " + ex.Message);
        }
    }
}
