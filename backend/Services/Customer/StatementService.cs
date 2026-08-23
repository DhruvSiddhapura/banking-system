using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record StatementResult(bool Success, string Message, int? RequestId = null, object? StatementData = null);

public class StatementService
{
    private readonly DbConnection _db;

    public StatementService(DbConnection db)
    {
        _db = db;
    }

    public async Task<StatementResult> RequestStatementAsync(int userId, string userRole, int accountId, DateTime fromDate, DateTime toDate, string format = "PDF")
    {
        // Rule 15.11: Date range requests must have a valid start date <= end date
        if (toDate < fromDate)
        {
            return new StatementResult(false, "Invalid date range: End date must be greater than or equal to start date.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Verify account exists
        var accCmd = new SqlCommand("SELECT CustomerId, AccountNumber, AccountType, Balance FROM Accounts WHERE AccountId = @AccountId", conn);
        accCmd.Parameters.AddWithValue("@AccountId", accountId);

        int ownerId = 0;
        string? accNum = null;
        string? accType = null;
        decimal balance = 0;

        using (var reader = await accCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                ownerId = reader.GetInt32(0);
                accNum = reader.GetString(1);
                accType = reader.GetString(2);
                balance = reader.GetDecimal(3);
            }
        }

        if (accNum == null) return new StatementResult(false, "Account not found.");

        // Rule 15.11: Requesting user must own the account (unless Admin)
        if (userRole != "Admin")
        {
            var userCmd = new SqlCommand("SELECT CustomerId FROM Users WHERE UserId = @UserId", conn);
            userCmd.Parameters.AddWithValue("@UserId", userId);
            var customerIdVal = await userCmd.ExecuteScalarAsync();

            if (customerIdVal == null || (int)customerIdVal != ownerId)
            {
                return new StatementResult(false, "Unauthorized. You can only request statements for accounts you own.");
            }
        }

        // Log request in StatementRequests
        var cmd = new SqlCommand(
            "INSERT INTO StatementRequests (AccountId, RequestedByUserId, FromDate, ToDate, Format, GeneratedAt) " +
            "VALUES (@AccountId, @UserId, @FromDate, @ToDate, @Format, SYSUTCDATETIME()); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@FromDate", fromDate);
        cmd.Parameters.AddWithValue("@ToDate", toDate);
        cmd.Parameters.AddWithValue("@Format", format);

        var requestId = (int)await cmd.ExecuteScalarAsync()!;

        // Fetch matching transactions (Rule 15.11: generated live to ensure consistency)
        var transCmd = new SqlCommand(
            "SELECT TransactionId, TransactionNumber, TransactionType, Amount, Status, Remarks, CreatedAt " +
            "FROM Transactions " +
            "WHERE (FromAccountId = @AccountId OR ToAccountId = @AccountId) AND CreatedAt BETWEEN @FromDate AND @ToDate " +
            "ORDER BY CreatedAt ASC", conn);
        transCmd.Parameters.AddWithValue("@AccountId", accountId);
        transCmd.Parameters.AddWithValue("@FromDate", fromDate.Date);
        transCmd.Parameters.AddWithValue("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1)); // End of day

        var transactions = new List<object>();
        using (var reader = await transCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                transactions.Add(new
                {
                    TransactionId = reader.GetInt64(0),
                    TransactionNumber = reader.GetString(1),
                    TransactionType = reader.GetString(2),
                    Amount = reader.GetDecimal(3),
                    Status = reader.GetString(4),
                    Remarks = reader.IsDBNull(5) ? null : reader.GetString(5),
                    CreatedAt = reader.GetDateTime(6)
                });
            }
        }

        var statementData = new
        {
            RequestId = requestId,
            AccountId = accountId,
            AccountNumber = accNum,
            AccountType = accType,
            CurrentBalance = balance,
            FromDate = fromDate,
            ToDate = toDate,
            Format = format,
            GeneratedAt = DateTime.UtcNow,
            TransactionCount = transactions.Count,
            Transactions = transactions
        };

        return new StatementResult(true, "Statement generated successfully.", requestId, statementData);
    }

    public async Task<List<object>> GetStatementHistoryAsync(int userId, string userRole)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var sql = "SELECT r.StatementRequestId, r.AccountId, a.AccountNumber, r.FromDate, r.ToDate, r.Format, r.GeneratedAt " +
                  "FROM StatementRequests r JOIN Accounts a ON r.AccountId = a.AccountId";

        if (userRole != "Admin")
        {
            sql += " WHERE r.RequestedByUserId = @UserId";
        }
        sql += " ORDER BY r.GeneratedAt DESC";

        var cmd = new SqlCommand(sql, conn);
        if (userRole != "Admin")
        {
            cmd.Parameters.AddWithValue("@UserId", userId);
        }

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    RequestId = reader.GetInt32(0),
                    AccountId = reader.GetInt32(1),
                    AccountNumber = reader.GetString(2),
                    FromDate = reader.GetDateTime(3),
                    ToDate = reader.GetDateTime(4),
                    Format = reader.GetString(5),
                    GeneratedAt = reader.GetDateTime(6)
                });
            }
        }
        return list;
    }
}
