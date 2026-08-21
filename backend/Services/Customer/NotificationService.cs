using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public class NotificationService
{
    private readonly DbConnection _db;

    public NotificationService(DbConnection db)
    {
        _db = db;
    }

    public async Task<bool> SendNotificationAsync(int userId, string notificationType, string message)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Enforce: Notification delivery must not block the core action (log error but return success to caller if failed)
        try
        {
            var cmd = new SqlCommand(
                "INSERT INTO Notifications (UserId, NotificationType, Message, IsRead, CreatedAt) " +
                "VALUES (@UserId, @Type, @Message, 0, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@Type", notificationType);
            cmd.Parameters.AddWithValue("@Message", message);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
        catch
        {
            // Fail silently or log error so core actions aren't interrupted (Rule 15.10)
            return false;
        }
    }

    public async Task<List<object>> GetUserNotificationsAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT NotificationId, NotificationType, Message, IsRead, CreatedAt FROM Notifications WHERE UserId = @UserId ORDER BY CreatedAt DESC", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    NotificationId = reader.GetInt64(0),
                    NotificationType = reader.GetString(1),
                    Message = reader.GetString(2),
                    IsRead = reader.GetBoolean(3),
                    CreatedAt = reader.GetDateTime(4)
                });
            }
        }
        return list;
    }

    public async Task<bool> MarkAsReadAsync(long notificationId, int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Notifications SET IsRead = 1 WHERE NotificationId = @Id AND UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@Id", notificationId);
        cmd.Parameters.AddWithValue("@UserId", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> MarkAllAsReadAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Notifications SET IsRead = 1 WHERE UserId = @UserId AND IsRead = 0", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        return await cmd.ExecuteNonQueryAsync() >= 0;
    }

    public async Task<bool> DeleteNotificationAsync(long notificationId, int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("DELETE FROM Notifications WHERE NotificationId = @Id AND UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@Id", notificationId);
        cmd.Parameters.AddWithValue("@UserId", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAllNotificationsAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("DELETE FROM Notifications WHERE UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        return await cmd.ExecuteNonQueryAsync() >= 0;
    }

    public async Task<int?> GetUserIdFromCustomerAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT UserId FROM Users WHERE CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        var res = await cmd.ExecuteScalarAsync();
        return res != null ? Convert.ToInt32(res) : null;
    }

    public async Task<int?> GetUserIdFromAccountAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT UserId FROM Users WHERE CustomerId = (SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId)", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);
        var res = await cmd.ExecuteScalarAsync();
        return res != null ? Convert.ToInt32(res) : null;
    }

    public async Task<int?> GetUserIdFromCardAsync(int cardId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT UserId FROM Users WHERE CustomerId = (SELECT CustomerId FROM Accounts a JOIN Cards c ON a.AccountId = c.AccountId WHERE c.CardId = @CardId)", conn);
        cmd.Parameters.AddWithValue("@CardId", cardId);
        var res = await cmd.ExecuteScalarAsync();
        return res != null ? Convert.ToInt32(res) : null;
    }

    public async Task<int?> GetUserIdFromLoanAsync(int loanId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT UserId FROM Users WHERE CustomerId = (SELECT CustomerId FROM Loans WHERE LoanId = @LoanId)", conn);
        cmd.Parameters.AddWithValue("@LoanId", loanId);
        var res = await cmd.ExecuteScalarAsync();
        return res != null ? Convert.ToInt32(res) : null;
    }

    public async Task<bool> SendNotificationToCustomerAsync(int customerId, string type, string message)
    {
        var userId = await GetUserIdFromCustomerAsync(customerId);
        if (userId.HasValue)
        {
            return await SendNotificationAsync(userId.Value, type, message);
        }
        return false;
    }

    public async Task<bool> SendNotificationToAccountAsync(int accountId, string type, string message)
    {
        var userId = await GetUserIdFromAccountAsync(accountId);
        if (userId.HasValue)
        {
            return await SendNotificationAsync(userId.Value, type, message);
        }
        return false;
    }

    public async Task<bool> SendNotificationToCardAsync(int cardId, string type, string message)
    {
        var userId = await GetUserIdFromCardAsync(cardId);
        if (userId.HasValue)
        {
            return await SendNotificationAsync(userId.Value, type, message);
        }
        return false;
    }

    public async Task<bool> SendNotificationToLoanAsync(int loanId, string type, string message)
    {
        var userId = await GetUserIdFromLoanAsync(loanId);
        if (userId.HasValue)
        {
            return await SendNotificationAsync(userId.Value, type, message);
        }
        return false;
    }

    public async Task<bool> SendNotificationToAdminsAsync(string type, string message)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        try
        {
            var adminCmd = new SqlCommand("SELECT UserId FROM Users WHERE UserRole = 'Admin' AND IsActive = 1", conn);
            var adminIds = new List<int>();
            using (var reader = await adminCmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    adminIds.Add(reader.GetInt32(0));
                }
            }

            int count = 0;
            foreach (var adminId in adminIds)
            {
                var cmd = new SqlCommand(
                    "INSERT INTO Notifications (UserId, NotificationType, Message, IsRead, CreatedAt) " +
                    "VALUES (@UserId, @Type, @Message, 0, SYSUTCDATETIME())", conn);
                cmd.Parameters.AddWithValue("@UserId", adminId);
                cmd.Parameters.AddWithValue("@Type", type);
                cmd.Parameters.AddWithValue("@Message", message);
                if (await cmd.ExecuteNonQueryAsync() > 0)
                {
                    count++;
                }
            }
            return count > 0;
        }
        catch
        {
            return false;
        }
    }
}
