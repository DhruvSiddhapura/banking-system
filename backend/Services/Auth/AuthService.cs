using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Auth;

public record AuthResult(bool Success, string Message, string? AccessToken = null, string? RefreshToken = null, int? UserId = null);

public class AuthService
{
    private readonly DbConnection _db;
    private readonly JwtHelper _jwt;

    public AuthService(DbConnection db, JwtHelper jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<AuthResult> RegisterUserAsync(
        string username, 
        string email, 
        string password, 
        string firstName, 
        string lastName, 
        string? gender, 
        DateTime dob, 
        string phone, 
        string customerType, 
        string accountType, 
        decimal initialDeposit, 
        string currency,
        string addressLine1,
        string? addressLine2,
        string city,
        string state,
        string postalCode,
        string country,
        string addressType,
        string panNumber,
        string aadhaarNumber,
        string? drivingLicenceNumber,
        string? passportNumber
    )
    {
        // Password complexity check
        if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
        {
            return new AuthResult(false, "Password must be at least 8 characters long, and contain at least one uppercase letter and one digit.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();

        try
        {
            // 1. Check User uniqueness
            var checkCmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Username = @Username OR Email = @Email", conn, transaction);
            checkCmd.Parameters.AddWithValue("@Username", username);
            checkCmd.Parameters.AddWithValue("@Email", email);
            if ((int)(await checkCmd.ExecuteScalarAsync() ?? 0) > 0)
            {
                return new AuthResult(false, "Username or Email is already registered.");
            }

            // 2. Check Customer uniqueness
            var checkCustCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE Email = @Email OR Phone = @Phone", conn, transaction);
            checkCustCmd.Parameters.AddWithValue("@Email", email);
            checkCustCmd.Parameters.AddWithValue("@Phone", phone);
            if ((int)(await checkCustCmd.ExecuteScalarAsync() ?? 0) > 0)
            {
                return new AuthResult(false, "A customer with the same email or phone number is already registered.");
            }

            // 3. Generate unique CustomerNumber
            var rng = new Random();
            string customerNumber;
            bool isUnique = false;
            do
            {
                customerNumber = "CUST" + rng.Next(100000, 999999);
                var uniqueCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE CustomerNumber = @CustNum", conn, transaction);
                uniqueCmd.Parameters.AddWithValue("@CustNum", customerNumber);
                isUnique = (int)(await uniqueCmd.ExecuteScalarAsync() ?? 0) == 0;
            } while (!isUnique);

            // 4. Insert Customer (KYCStatus = 'Pending', save doc numbers)
            var custCmd = new SqlCommand(
                "INSERT INTO Customers (CustomerNumber, FirstName, LastName, Gender, DOB, Email, Phone, CustomerType, KYCStatus, IsActive, CreatedAt, PanNumber, AadhaarNumber, DrivingLicenceNumber, PassportNumber) " +
                "VALUES (@CustomerNumber, @FirstName, @LastName, @Gender, @DOB, @Email, @Phone, @CustomerType, 'Pending', 1, SYSUTCDATETIME(), @Pan, @Aadhaar, @DL, @Passport); " +
                "SELECT CAST(scope_identity() AS int);", conn, transaction);
            custCmd.Parameters.AddWithValue("@CustomerNumber", customerNumber);
            custCmd.Parameters.AddWithValue("@FirstName", firstName);
            custCmd.Parameters.AddWithValue("@LastName", lastName);
            custCmd.Parameters.AddWithValue("@Gender", (object?)gender ?? DBNull.Value);
            custCmd.Parameters.AddWithValue("@DOB", dob);
            custCmd.Parameters.AddWithValue("@Email", email);
            custCmd.Parameters.AddWithValue("@Phone", phone);
            custCmd.Parameters.AddWithValue("@CustomerType", customerType);
            custCmd.Parameters.AddWithValue("@Pan", panNumber);
            custCmd.Parameters.AddWithValue("@Aadhaar", aadhaarNumber);
            custCmd.Parameters.AddWithValue("@DL", (object?)drivingLicenceNumber ?? DBNull.Value);
            custCmd.Parameters.AddWithValue("@Passport", (object?)passportNumber ?? DBNull.Value);

            int customerId = (int)await custCmd.ExecuteScalarAsync()!;

            // 4.5. Insert Customer Address
            var addrCmd = new SqlCommand(
                "INSERT INTO CustomerAddresses (CustomerId, AddressLine1, AddressLine2, City, State, PostalCode, Country, IsPrimary) " +
                "VALUES (@CustomerId, @Line1, @Line2, @City, @State, @PostalCode, @Country, 1)", conn, transaction);
            addrCmd.Parameters.AddWithValue("@CustomerId", customerId);
            addrCmd.Parameters.AddWithValue("@Line1", addressLine1);
            addrCmd.Parameters.AddWithValue("@Line2", (object?)addressLine2 ?? DBNull.Value);
            addrCmd.Parameters.AddWithValue("@City", city);
            addrCmd.Parameters.AddWithValue("@State", state);
            addrCmd.Parameters.AddWithValue("@PostalCode", postalCode);
            addrCmd.Parameters.AddWithValue("@Country", country);
            await addrCmd.ExecuteNonQueryAsync();

            // 5. Insert User (RoleId = 2 for Customer)
            var passHash = PasswordHasher.HashPassword(password);
            var insertUserCmd = new SqlCommand(
                "INSERT INTO Users (Username, Email, PasswordHash, CustomerId, RoleId, IsLocked, FailedLoginCount, IsActive, CreatedAt) " +
                "VALUES (@Username, @Email, @PasswordHash, @CustomerId, 2, 0, 0, 1, SYSUTCDATETIME()); " +
                "SELECT CAST(scope_identity() AS int);", conn, transaction);
            insertUserCmd.Parameters.AddWithValue("@Username", username);
            insertUserCmd.Parameters.AddWithValue("@Email", email);
            insertUserCmd.Parameters.AddWithValue("@PasswordHash", passHash);
            insertUserCmd.Parameters.AddWithValue("@CustomerId", customerId);

            int newUserId = (int)await insertUserCmd.ExecuteScalarAsync()!;

            // 6. Insert User Profile
            var profileCmd = new SqlCommand("INSERT INTO Profiles (UserId, Theme) VALUES (@UserId, 'Light')", conn, transaction);
            profileCmd.Parameters.AddWithValue("@UserId", newUserId);
            await profileCmd.ExecuteNonQueryAsync();

            // 7. Generate unique ApplicationNumber
            string appNumber = "ATB-APP-" + DateTime.UtcNow.Year + "-" + rng.Next(100000, 999999);
            string dbAccountType = (accountType == "Checking" || accountType == "Current") ? "Current" : "Savings";

            // 8. Insert Account Opening Application (KycStatus='Pending', AccountStatus='Pending', OverallStatus='UnderReview')
            var appInsertCmd = new SqlCommand(
                "INSERT INTO AccountOpeningApplications (ApplicationNumber, CustomerId, RequestedAccountType, InitialDeposit, Currency, KycStatus, AccountStatus, OverallStatus, SubmittedAt) " +
                "VALUES (@AppNum, @CustomerId, @AccountType, @Deposit, @Currency, 'Pending', 'Pending', 'UnderReview', SYSUTCDATETIME())", conn, transaction);
            appInsertCmd.Parameters.AddWithValue("@AppNum", appNumber);
            appInsertCmd.Parameters.AddWithValue("@CustomerId", customerId);
            appInsertCmd.Parameters.AddWithValue("@AccountType", dbAccountType);
            appInsertCmd.Parameters.AddWithValue("@Deposit", initialDeposit);
            appInsertCmd.Parameters.AddWithValue("@Currency", currency);
            await appInsertCmd.ExecuteNonQueryAsync();

            transaction.Commit();
            return new AuthResult(true, "Account opening application successfully submitted.", UserId: newUserId);
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            return new AuthResult(false, "System transaction error during registration: " + ex.Message);
        }
    }

    public async Task<AuthResult> LinkUserToCustomerAsync(int userId, int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Verify customer exists
        var checkCust = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE CustomerId = @CustomerId AND IsActive = 1", conn);
        checkCust.Parameters.AddWithValue("@CustomerId", customerId);
        if ((int)(await checkCust.ExecuteScalarAsync() ?? 0) == 0)
        {
            return new AuthResult(false, "Active customer record not found.");
        }

        // Link
        var linkCmd = new SqlCommand("UPDATE Users SET CustomerId = @CustomerId, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn);
        linkCmd.Parameters.AddWithValue("@CustomerId", customerId);
        linkCmd.Parameters.AddWithValue("@UserId", userId);
        var rows = await linkCmd.ExecuteNonQueryAsync();

        if (rows == 0) return new AuthResult(false, "User not found.");
        return new AuthResult(true, "User successfully linked to customer.");
    }

    public async Task<AuthResult> LoginAsync(string username, string password)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get user details
        var cmd = new SqlCommand(
            "SELECT u.UserId, u.PasswordHash, u.IsLocked, u.FailedLoginCount, u.IsActive, r.RoleName, u.CustomerId " +
            "FROM Users u JOIN Roles r ON u.RoleId = r.RoleId WHERE u.Username = @Username OR u.Email = @Username", conn);
        cmd.Parameters.AddWithValue("@Username", username);

        int userId = 0;
        string? passwordHash = null;
        bool isLocked = false;
        int failedLoginCount = 0;
        bool isActive = false;
        string? roleName = null;
        int? customerId = null;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                userId = reader.GetInt32(0);
                passwordHash = reader.GetString(1);
                isLocked = reader.GetBoolean(2);
                failedLoginCount = reader.GetInt32(3);
                isActive = reader.GetBoolean(4);
                roleName = reader.GetString(5);
                customerId = reader.IsDBNull(6) ? null : reader.GetInt32(6);
            }
        }

        if (passwordHash == null)
        {
            _ = ServiceManager.Audit.LogAuditAsync(null, "Auth", "Login", "User", username, "Failed", "User not found.");
            return new AuthResult(false, "Invalid username or password.");
        }

        if (!isActive)
        {
            _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "Login", "User", username, "Failed", "Account deactivated.");
            return new AuthResult(false, "Account is deactivated.");
        }

        if (isLocked)
        {
            _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "Login", "User", username, "Failed", "Account locked.");
            return new AuthResult(false, "Account is locked due to too many failed login attempts.");
        }

        // Check if customer is deactivated (if linked)
        if (customerId.HasValue)
        {
            var custCheck = new SqlCommand("SELECT IsActive FROM Customers WHERE CustomerId = @CustomerId", conn);
            custCheck.Parameters.AddWithValue("@CustomerId", customerId.Value);
            var isCustActive = (bool)(await custCheck.ExecuteScalarAsync() ?? false);
            if (!isCustActive)
            {
                _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "Login", "User", username, "Failed", "Linked customer record deactivated.");
                return new AuthResult(false, "Linked customer record is deactivated. Login blocked.");
            }
        }

        // Verify password
        if (!PasswordHasher.VerifyPassword(password, passwordHash))
        {
            failedLoginCount++;
            var updateFailed = new SqlCommand(
                "UPDATE Users SET FailedLoginCount = @Count, " +
                "IsLocked = CASE WHEN @Count >= 5 THEN 1 ELSE IsLocked END " +
                "WHERE UserId = @UserId", conn);
            updateFailed.Parameters.AddWithValue("@Count", failedLoginCount);
            updateFailed.Parameters.AddWithValue("@UserId", userId);
            await updateFailed.ExecuteNonQueryAsync();

            _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "Login", "User", username, "Failed", $"Invalid password attempt ({failedLoginCount}/5).");

            if (failedLoginCount >= 5)
            {
                return new AuthResult(false, "Account locked due to 5 consecutive failed login attempts.");
            }
            return new AuthResult(false, "Invalid username or password.");
        }

        // Success - Reset failed count & Update last login
        var resetCmd = new SqlCommand("UPDATE Users SET FailedLoginCount = 0, LastLoginAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn);
        resetCmd.Parameters.AddWithValue("@UserId", userId);
        await resetCmd.ExecuteNonQueryAsync();

        _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "Login", "User", userId.ToString(), "Success", $"User '{username}' logged in successfully.");

        // Get permissions
        var perms = new List<string>();
        var permsCmd = new SqlCommand(
            "SELECT p.PermissionName FROM RolePermissions rp " +
            "JOIN Permissions p ON rp.PermissionId = p.PermissionId " +
            "JOIN Users u ON u.RoleId = rp.RoleId WHERE u.UserId = @UserId", conn);
        permsCmd.Parameters.AddWithValue("@UserId", userId);
        using (var reader = await permsCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                perms.Add(reader.GetString(0));
            }
        }

        // Issue tokens
        var accessToken = _jwt.GenerateAccessToken(userId, username, roleName!, perms);
        var refreshToken = _jwt.GenerateRefreshToken();

        // Save session
        var sessionCmd = new SqlCommand(
            "INSERT INTO UserSessions (UserId, Token, CreatedAt, ExpiresAt, IsRevoked) " +
            "VALUES (@UserId, @Token, SYSUTCDATETIME(), DATEADD(day, 7, SYSUTCDATETIME()), 0)", conn);
        sessionCmd.Parameters.AddWithValue("@UserId", userId);
        sessionCmd.Parameters.AddWithValue("@Token", refreshToken);
        await sessionCmd.ExecuteNonQueryAsync();

        return new AuthResult(true, "Login successful.", accessToken, refreshToken, userId);
    }

    public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var sessionCmd = new SqlCommand(
            "SELECT s.UserId, u.Username, r.RoleName, s.ExpiresAt, s.IsRevoked " +
            "FROM UserSessions s " +
            "JOIN Users u ON s.UserId = u.UserId " +
            "JOIN Roles r ON u.RoleId = r.RoleId " +
            "WHERE s.Token = @Token", conn);
        sessionCmd.Parameters.AddWithValue("@Token", refreshToken);

        int userId = 0;
        string? username = null;
        string? roleName = null;
        DateTime expiresAt = DateTime.MinValue;
        bool isRevoked = true;

        using (var reader = await sessionCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                userId = reader.GetInt32(0);
                username = reader.GetString(1);
                roleName = reader.GetString(2);
                expiresAt = reader.GetDateTime(3);
                isRevoked = reader.GetBoolean(4);
            }
        }

        if (username == null || isRevoked || expiresAt < DateTime.UtcNow)
        {
            return new AuthResult(false, "Invalid or expired session.");
        }

        // Get permissions
        var perms = new List<string>();
        var permsCmd = new SqlCommand(
            "SELECT p.PermissionName FROM RolePermissions rp " +
            "JOIN Permissions p ON rp.PermissionId = p.PermissionId " +
            "JOIN Users u ON u.RoleId = rp.RoleId WHERE u.UserId = @UserId", conn);
        permsCmd.Parameters.AddWithValue("@UserId", userId);
        using (var reader = await permsCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                perms.Add(reader.GetString(0));
            }
        }

        var newAccessToken = _jwt.GenerateAccessToken(userId, username, roleName!, perms);
        return new AuthResult(true, "Token refreshed successfully.", newAccessToken, refreshToken);
    }

    public async Task<AuthResult> LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return new AuthResult(false, "No session token provided.");

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var logoutCmd = new SqlCommand(
            "UPDATE UserSessions SET IsRevoked = 1 WHERE Token = @Token; " +
            "UPDATE Users SET LastLogoutAt = SYSUTCDATETIME() WHERE UserId = (SELECT UserId FROM UserSessions WHERE Token = @Token)", conn);
        logoutCmd.Parameters.AddWithValue("@Token", refreshToken);
        var rows = await logoutCmd.ExecuteNonQueryAsync();

        if (rows == 0) return new AuthResult(false, "Session not found.");
        return new AuthResult(true, "Logged out successfully.");
    }

    public async Task<AuthResult> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        if (newPassword.Length < 8 || !newPassword.Any(char.IsUpper) || !newPassword.Any(char.IsDigit))
        {
            return new AuthResult(false, "Password must be at least 8 characters long, and contain at least one uppercase letter and one digit.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT PasswordHash FROM Users WHERE UserId = @UserId AND IsActive = 1", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        var currentHash = await cmd.ExecuteScalarAsync() as string;

        if (currentHash == null || !PasswordHasher.VerifyPassword(oldPassword, currentHash))
        {
            return new AuthResult(false, "Invalid current password.");
        }

        var newHash = PasswordHasher.HashPassword(newPassword);

        // Update password and revoke all sessions (Rule 15.2 Invalidation)
        using (var transaction = conn.BeginTransaction())
        {
            try
            {
                var updateCmd = new SqlCommand("UPDATE Users SET PasswordHash = @Hash, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn, transaction);
                updateCmd.Parameters.AddWithValue("@Hash", newHash);
                updateCmd.Parameters.AddWithValue("@UserId", userId);
                await updateCmd.ExecuteNonQueryAsync();

                var revokeCmd = new SqlCommand("UPDATE UserSessions SET IsRevoked = 1 WHERE UserId = @UserId", conn, transaction);
                revokeCmd.Parameters.AddWithValue("@UserId", userId);
                await revokeCmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new AuthResult(false, "Failed to change password: " + ex.Message);
            }
        }

        // Send Notification to User safely without blocking core action
        try
        {
            await ServiceManager.Notification.SendNotificationAsync(userId, "Profile", "Your profile login password has been successfully updated.");
            _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "ChangePassword", "User", userId.ToString(), "Success", "User updated password successfully.");
        }
        catch { }

        return new AuthResult(true, "Password changed successfully. All sessions revoked.");
    }

    public async Task<AuthResult> ForgotPasswordAsync(string email)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var checkCmd = new SqlCommand("SELECT UserId FROM Users WHERE Email = @Email AND IsActive = 1", conn);
        checkCmd.Parameters.AddWithValue("@Email", email);
        var userIdVal = await checkCmd.ExecuteScalarAsync();

        if (userIdVal == null)
        {
            return new AuthResult(false, "No active user registered with this email address.");
        }

        var userId = (int)userIdVal;
        var token = Guid.NewGuid().ToString("N");

        // Insert reset token valid for 15 minutes (Rule 15.1 reset token window)
        var resetCmd = new SqlCommand(
            "INSERT INTO PasswordResetTokens (UserId, Token, ExpiresAt, IsUsed, CreatedAt) " +
            "VALUES (@UserId, @Token, DATEADD(minute, 15, SYSUTCDATETIME()), 0, SYSUTCDATETIME())", conn);
        resetCmd.Parameters.AddWithValue("@UserId", userId);
        resetCmd.Parameters.AddWithValue("@Token", token);
        await resetCmd.ExecuteNonQueryAsync();

        return new AuthResult(true, "Password reset token generated.", AccessToken: token); // Return token for mock email delivery
    }

    public async Task<AuthResult> ResetPasswordAsync(string token, string newPassword)
    {
        if (newPassword.Length < 8 || !newPassword.Any(char.IsUpper) || !newPassword.Any(char.IsDigit))
        {
            return new AuthResult(false, "Password must be at least 8 characters long, and contain at least one uppercase letter and one digit.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get valid token details (Rule 15.1 reset token window & single use)
        var checkCmd = new SqlCommand(
            "SELECT ResetTokenId, UserId FROM PasswordResetTokens " +
            "WHERE Token = @Token AND IsUsed = 0 AND ExpiresAt > SYSUTCDATETIME()", conn);
        checkCmd.Parameters.AddWithValue("@Token", token);

        int tokenId = 0;
        int userId = 0;

        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                tokenId = reader.GetInt32(0);
                userId = reader.GetInt32(1);
            }
        }

        if (tokenId == 0)
        {
            return new AuthResult(false, "Invalid or expired password reset token.");
        }

        var newHash = PasswordHasher.HashPassword(newPassword);

        var transaction = conn.BeginTransaction();
        try
        {
            // Mark token as used
            var useCmd = new SqlCommand("UPDATE PasswordResetTokens SET IsUsed = 1 WHERE ResetTokenId = @TokenId", conn, transaction);
            useCmd.Parameters.AddWithValue("@TokenId", tokenId);
            await useCmd.ExecuteNonQueryAsync();

            // Update user password and revoke all sessions (Rule 15.2 Invalidation)
            var updateCmd = new SqlCommand("UPDATE Users SET PasswordHash = @Hash, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Hash", newHash);
            updateCmd.Parameters.AddWithValue("@UserId", userId);
            await updateCmd.ExecuteNonQueryAsync();

            var revokeCmd = new SqlCommand("UPDATE UserSessions SET IsRevoked = 1 WHERE UserId = @UserId", conn, transaction);
            revokeCmd.Parameters.AddWithValue("@UserId", userId);
            await revokeCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            _ = ServiceManager.Audit.LogAuditAsync(userId, "Auth", "ResetPassword", "User", userId.ToString(), "Success", "Password reset using OTP token.");
            return new AuthResult(true, "Password reset successful. All active sessions invalidated.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new AuthResult(false, "Password reset failed: " + ex.Message);
        }
    }

    public async Task<bool> IsUsernameAvailableAsync(string username)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Username = @Username", conn);
        cmd.Parameters.AddWithValue("@Username", username);
        return (int)(await cmd.ExecuteScalarAsync() ?? 0) == 0;
    }

    public async Task<bool> UnlockUserAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("UPDATE Users SET IsLocked = 0, FailedLoginCount = 0, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<object?> GetCurrentUserDetailsAsync(int userId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand(
            "SELECT u.UserId, u.Username, u.Email, r.RoleName, u.CustomerId, u.LastLoginAt " +
            "FROM Users u JOIN Roles r ON u.RoleId = r.RoleId WHERE u.UserId = @UserId", conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                UserId = reader.GetInt32(0),
                Username = reader.GetString(1),
                Email = reader.GetString(2),
                Role = reader.GetString(3),
                CustomerId = reader.IsDBNull(4) ? null : (int?)reader.GetInt32(4),
                LastLoginAt = reader.IsDBNull(5) ? null : (DateTime?)reader.GetDateTime(5)
            };
        }
        return null;
    }
}
