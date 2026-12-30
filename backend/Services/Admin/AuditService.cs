using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Admin;

public class AuditService
{
    private readonly DbConnection _db;

    public AuditService(DbConnection db)
    {
        _db = db;
    }

    public async Task<bool> LogAuditAsync(int? userId, string module, string action, string? entityName, string? entityId, string status, string? details)
    {
        // Enforce: Only inserts allowed (immutability)
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        try
        {
            var cmd = new SqlCommand(
                "INSERT INTO AuditLogs (UserId, Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES (@UserId, @Module, @Action, @EntityName, @EntityId, @Status, @Details, SYSUTCDATETIME())", conn);
            
            cmd.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Module", module);
            cmd.Parameters.AddWithValue("@Action", action);
            cmd.Parameters.AddWithValue("@EntityName", (object?)entityName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@EntityId", (object?)entityId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@Details", (object?)details ?? DBNull.Value);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }
        catch
        {
            // Fail silently or log to diagnostic log so core flow is not blocked
            return false;
        }
    }

    public async Task<List<object>> GetAuditLogsAsync(
        int? userId = null, 
        string? module = null, 
        DateTime? fromDate = null, 
        DateTime? toDate = null, 
        string? search = null, 
        string? action = null, 
        string? performedBy = null, 
        string? status = null)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var sql = @"
            SELECT a.AuditLogId, a.UserId, u.Username, a.Module, a.Action, a.EntityName, a.EntityId, a.Status, a.Details, a.Timestamp, r.RoleName
            FROM AuditLogs a 
            LEFT JOIN Users u ON a.UserId = u.UserId 
            LEFT JOIN Roles r ON u.RoleId = r.RoleId
            WHERE 1=1";

        if (userId.HasValue) sql += " AND a.UserId = @UserId";
        if (!string.IsNullOrEmpty(module) && module != "All") sql += " AND a.Module = @Module";
        if (fromDate.HasValue) sql += " AND a.Timestamp >= @FromDate";
        if (toDate.HasValue) sql += " AND a.Timestamp <= @ToDate";
        if (!string.IsNullOrEmpty(action) && action != "All") sql += " AND a.Action = @Action";
        if (!string.IsNullOrEmpty(status) && status != "All") sql += " AND a.Status = @Status";

        if (!string.IsNullOrEmpty(performedBy) && performedBy != "All")
        {
            if (performedBy == "System")
            {
                sql += " AND a.UserId IS NULL";
            }
            else if (performedBy == "Customer")
            {
                sql += " AND u.RoleId = 2";
            }
            else if (performedBy == "Administrator")
            {
                sql += " AND u.RoleId = 1";
            }
        }

        if (!string.IsNullOrEmpty(search))
        {
            sql += " AND (a.Details LIKE @Search OR a.EntityId LIKE @Search OR a.Action LIKE @Search OR u.Username LIKE @Search OR CAST(a.AuditLogId AS VARCHAR) LIKE @Search)";
        }

        sql += " ORDER BY a.Timestamp DESC";

        var cmd = new SqlCommand(sql, conn);
        if (userId.HasValue) cmd.Parameters.AddWithValue("@UserId", userId.Value);
        if (!string.IsNullOrEmpty(module) && module != "All") cmd.Parameters.AddWithValue("@Module", module);
        if (fromDate.HasValue) cmd.Parameters.AddWithValue("@FromDate", fromDate.Value);
        if (toDate.HasValue) cmd.Parameters.AddWithValue("@ToDate", toDate.Value);
        if (!string.IsNullOrEmpty(action) && action != "All") cmd.Parameters.AddWithValue("@Action", action);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    AuditLogId = reader.GetInt64(0),
                    UserId = reader.IsDBNull(1) ? null : (int?)reader.GetInt32(1),
                    Username = reader.IsDBNull(2) ? "System" : reader.GetString(2),
                    Module = reader.GetString(3),
                    Action = reader.GetString(4),
                    EntityName = reader.IsDBNull(5) ? null : reader.GetString(5),
                    EntityId = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Status = reader.GetString(7),
                    Details = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Timestamp = reader.GetDateTime(9),
                    RoleName = reader.IsDBNull(10) ? "System" : reader.GetString(10)
                });
            }
        }
        return list;
    }

    public async Task<object> GetAuditOverviewStatsAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var totalCmd = new SqlCommand("SELECT COUNT(1) FROM AuditLogs", conn);
        long totalRecords = Convert.ToInt64(await totalCmd.ExecuteScalarAsync() ?? 0);

        var todayCmd = new SqlCommand("SELECT COUNT(1) FROM AuditLogs WHERE CAST(Timestamp AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayLogs = Convert.ToInt32(await todayCmd.ExecuteScalarAsync() ?? 0);

        var statsCmd = new SqlCommand(@"
            SELECT 
                COUNT(CASE WHEN Action = 'Login' AND Status = 'Success' THEN 1 END) AS SuccessfulLogins,
                COUNT(CASE WHEN Action = 'Login' AND Status = 'Failed' THEN 1 END) AS FailedLogins,
                COUNT(CASE WHEN Action = 'ChangePassword' OR Action = 'ResetPassword' THEN 1 END) AS PasswordChanges,
                COUNT(CASE WHEN Action = 'Deposit' AND Status = 'Success' THEN 1 END) AS Deposits,
                COUNT(CASE WHEN Action = 'Withdraw' AND Status = 'Success' THEN 1 END) AS Withdrawals,
                COUNT(CASE WHEN Action = 'Transfer' AND Status = 'Success' THEN 1 END) AS Transfers,
                COUNT(CASE WHEN Action = 'ApproveKYC' OR Action = 'VerifyKYC' OR Action = 'ApproveCustomer' THEN 1 END) AS KYCApprovals,
                COUNT(CASE WHEN Action = 'ApproveLoan' THEN 1 END) AS LoanApprovals,
                COUNT(CASE WHEN Action = 'IssueCard' THEN 1 END) AS CardIssues,
                COUNT(CASE WHEN Action = 'FreezeAccount' THEN 1 END) AS AccountFreezes,
                COUNT(CASE WHEN Action = 'LockUser' THEN 1 END) AS LockedUsers,
                COUNT(CASE WHEN Action = 'UnlockUser' THEN 1 END) AS UnlockedUsers,
                COUNT(CASE WHEN Action = 'FreezeAccount' THEN 1 END) AS FrozenAccounts,
                COUNT(CASE WHEN Action = 'BlockCard' THEN 1 END) AS BlockedCards
            FROM AuditLogs
            WHERE CAST(Timestamp AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);

        int successfulLogins = 0, failedLogins = 0, passwordChanges = 0;
        int deposits = 0, withdrawals = 0, transfers = 0;
        int kycApprovals = 0, loanApprovals = 0, cardIssues = 0, accountFreezes = 0;
        int lockedUsers = 0, unlockedUsers = 0, frozenAccounts = 0, blockedCards = 0;

        using (var reader = await statsCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                successfulLogins = reader.GetInt32(0);
                failedLogins = reader.GetInt32(1);
                passwordChanges = reader.GetInt32(2);
                deposits = reader.GetInt32(3);
                withdrawals = reader.GetInt32(4);
                transfers = reader.GetInt32(5);
                kycApprovals = reader.GetInt32(6);
                loanApprovals = reader.GetInt32(7);
                cardIssues = reader.GetInt32(8);
                accountFreezes = reader.GetInt32(9);
                lockedUsers = reader.GetInt32(10);
                unlockedUsers = reader.GetInt32(11);
                frozenAccounts = reader.GetInt32(12);
                blockedCards = reader.GetInt32(13);
            }
        }

        return new
        {
            TotalRecords = totalRecords,
            TodayLogs = todayLogs,
            SuccessfulLogins = successfulLogins,
            FailedLogins = failedLogins,
            PasswordChanges = passwordChanges,
            Deposits = deposits,
            Withdrawals = withdrawals,
            Transfers = transfers,
            KYCApprovals = kycApprovals,
            LoanApprovals = loanApprovals,
            CardIssues = cardIssues,
            AccountFreezes = accountFreezes,
            LockedUsers = lockedUsers,
            UnlockedUsers = unlockedUsers,
            FrozenAccounts = frozenAccounts,
            BlockedCards = blockedCards
        };
    }
}
