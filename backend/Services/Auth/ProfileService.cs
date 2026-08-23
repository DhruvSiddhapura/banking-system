using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Auth;

public record ProfileResult(bool Success, string Message, object? ProfileData = null);

public class ProfileService
{
    private readonly DbConnection _db;

    public ProfileService(DbConnection db)
    {
        _db = db;
    }

    public async Task<object?> GetProfileAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Self-heal: Ensure a profile record exists for this user
        var checkCmd = new SqlCommand("SELECT COUNT(1) FROM Profiles WHERE UserId = @UserId", conn);
        checkCmd.Parameters.AddWithValue("@UserId", userId);
        int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync() ?? 0);

        if (exists == 0)
        {
            var insertCmd = new SqlCommand("INSERT INTO Profiles (UserId, Theme) VALUES (@UserId, 'Dark')", conn);
            insertCmd.Parameters.AddWithValue("@UserId", userId);
            await insertCmd.ExecuteNonQueryAsync();
        }

        var cmd = new SqlCommand(@"
            SELECT p.ProfileId, p.UserId, p.ProfilePictureUrl, p.ContactEmail, p.ContactPhone, p.Theme, 
                   u.Username, u.Email AS UserMainEmail, u.IsActive, u.IsLocked, u.FailedLoginCount, u.CreatedAt, u.LastLoginAt, u.CustomerId,
                   r.RoleName, c.FirstName, c.LastName
            FROM Profiles p 
            JOIN Users u ON p.UserId = u.UserId 
            JOIN Roles r ON u.RoleId = r.RoleId
            LEFT JOIN Customers c ON u.CustomerId = c.CustomerId
            WHERE p.UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                ProfileId = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                ProfilePictureUrl = reader.IsDBNull(2) ? null : reader.GetString(2),
                ContactEmail = reader.IsDBNull(3) ? null : reader.GetString(3),
                ContactPhone = reader.IsDBNull(4) ? null : reader.GetString(4),
                Theme = reader.GetString(5),
                Username = reader.GetString(6),
                PrimaryEmail = reader.GetString(7),
                IsActive = reader.GetBoolean(8),
                IsLocked = reader.GetBoolean(9),
                FailedLoginCount = reader.GetInt32(10),
                CreatedAt = reader.GetDateTime(11),
                LastLoginAt = reader.IsDBNull(12) ? (DateTime?)null : reader.GetDateTime(12),
                CustomerId = reader.IsDBNull(13) ? (int?)null : reader.GetInt32(13),
                RoleName = reader.GetString(14),
                FirstName = reader.IsDBNull(15) ? null : reader.GetString(15),
                LastName = reader.IsDBNull(16) ? null : reader.GetString(16)
            };
        }
        return null;
    }

    public async Task<ProfileResult> UpdateProfileAsync(int userId, string? contactEmail, string? contactPhone, string theme, string? firstName = null, string? lastName = null)
    {
        // Theme validation
        if (theme != "Light" && theme != "Dark")
        {
            return new ProfileResult(false, "Invalid theme. Allowed values: Light, Dark.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var transaction = conn.BeginTransaction();
        try
        {
            var cmd = new SqlCommand(
                "UPDATE Profiles SET ContactEmail = @Email, ContactPhone = @Phone, Theme = @Theme, UpdatedAt = SYSUTCDATETIME() " +
                "WHERE UserId = @UserId", conn, transaction);
            cmd.Parameters.AddWithValue("@Email", (object?)contactEmail ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Phone", (object?)contactPhone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Theme", theme);
            cmd.Parameters.AddWithValue("@UserId", userId);
            await cmd.ExecuteNonQueryAsync();

            var getCustCmd = new SqlCommand("SELECT CustomerId FROM Users WHERE UserId = @UserId", conn, transaction);
            getCustCmd.Parameters.AddWithValue("@UserId", userId);
            var custIdObj = await getCustCmd.ExecuteScalarAsync();
            
            if (custIdObj != null && custIdObj != DBNull.Value)
            {
                int customerId = Convert.ToInt32(custIdObj);
                if (!string.IsNullOrEmpty(firstName) && !string.IsNullOrEmpty(lastName))
                {
                    var updateCustCmd = new SqlCommand("UPDATE Customers SET FirstName = @First, LastName = @Last, UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn, transaction);
                    updateCustCmd.Parameters.AddWithValue("@First", firstName);
                    updateCustCmd.Parameters.AddWithValue("@Last", lastName);
                    updateCustCmd.Parameters.AddWithValue("@CustomerId", customerId);
                    await updateCustCmd.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
            return new ProfileResult(true, "Profile preferences updated successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new ProfileResult(false, "Failed to update profile details: " + ex.Message);
        }
    }

    public async Task<ProfileResult> UploadProfilePictureAsync(int userId, string photoUrl)
    {
        // Rule 15.12 size/format checks (mock validation on photo URL)
        if (photoUrl.Length > 255)
        {
            return new ProfileResult(false, "Profile picture URL exceeds maximum length of 255 characters.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Profiles SET ProfilePictureUrl = @Url, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@Url", photoUrl);
        cmd.Parameters.AddWithValue("@UserId", userId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new ProfileResult(false, "Profile not found.");
        return new ProfileResult(true, "Profile picture updated successfully.");
    }
}
