using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record BeneficiaryResult(bool Success, string Message, int? BeneficiaryId = null);

public class BeneficiaryService
{
    private readonly DbConnection _db;

    public BeneficiaryService(DbConnection db)
    {
        _db = db;
    }

    public async Task<BeneficiaryResult> AddBeneficiaryAsync(int customerId, string beneficiaryAccountNumber, string? nickname, string beneficiaryType = "Internal", string? bankName = null, string? ifscCode = null)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Find the target beneficiary account
        var accCmd = new SqlCommand("SELECT AccountId, CustomerId, Status FROM Accounts WHERE AccountNumber = @AccNum", conn);
        accCmd.Parameters.AddWithValue("@AccNum", beneficiaryAccountNumber);

        int beneficiaryAccountId = 0;
        int targetCustomerId = 0;
        string? targetStatus = null;

        using (var reader = await accCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                beneficiaryAccountId = reader.GetInt32(0);
                targetCustomerId = reader.GetInt32(1);
                targetStatus = reader.GetString(2);
            }
        }

        if (beneficiaryAccountId == 0)
        {
            return new BeneficiaryResult(false, "Beneficiary account number not found.");
        }

        // Rule 15.5: Customer cannot add their own account
        if (targetCustomerId == customerId)
        {
            return new BeneficiaryResult(false, "You cannot add your own account as a beneficiary.");
        }

        // Rule 15.5: Beneficiary account must be Active
        if (targetStatus != "Active")
        {
            return new BeneficiaryResult(false, $"Beneficiary account is '{targetStatus}'. Only active accounts can be added as beneficiaries.");
        }

        // Rule 15.5: Duplicate Check
        var checkDup = new SqlCommand(
            "SELECT COUNT(1) FROM Beneficiaries WHERE CustomerId = @CustomerId AND BeneficiaryAccountId = @BeneficiaryAccountId", conn);
        checkDup.Parameters.AddWithValue("@CustomerId", customerId);
        checkDup.Parameters.AddWithValue("@BeneficiaryAccountId", beneficiaryAccountId);

        if ((int)(await checkDup.ExecuteScalarAsync() ?? 0) > 0)
        {
            return new BeneficiaryResult(false, "This beneficiary has already been added.");
        }

        // Insert
        var cmd = new SqlCommand(
            "INSERT INTO Beneficiaries (CustomerId, BeneficiaryAccountId, Nickname, BeneficiaryType, BankName, IFSCCode, IsActive, CreatedAt) " +
            "VALUES (@CustomerId, @BeneficiaryAccountId, @Nickname, @BeneficiaryType, @BankName, @IFSCCode, 1, SYSUTCDATETIME()); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@BeneficiaryAccountId", beneficiaryAccountId);
        cmd.Parameters.AddWithValue("@Nickname", (object?)nickname ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@BeneficiaryType", beneficiaryType);
        cmd.Parameters.AddWithValue("@BankName", (object?)bankName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@IFSCCode", (object?)ifscCode ?? DBNull.Value);

        var beneficiaryId = (int)await cmd.ExecuteScalarAsync()!;

        // Send Notification
        var nameCmd = new SqlCommand("SELECT FirstName + ' ' + LastName FROM Customers WHERE CustomerId = @CustId", conn);
        nameCmd.Parameters.AddWithValue("@CustId", targetCustomerId);
        string targetName = (await nameCmd.ExecuteScalarAsync() as string) ?? "Beneficiary";

        string notifMsg = $"Beneficiary {targetName} ({beneficiaryAccountNumber}) has been successfully added to your profile.";
        await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Profile", notifMsg);

        return new BeneficiaryResult(true, "Beneficiary successfully added.", beneficiaryId);
    }

    public async Task<BeneficiaryResult> RemoveBeneficiaryAsync(int customerId, int beneficiaryId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Fetch details before delete for notification
        var detailsCmd = new SqlCommand(
            "SELECT c.FirstName + ' ' + c.LastName FROM Beneficiaries b " +
            "JOIN Accounts a ON b.BeneficiaryAccountId = a.AccountId " +
            "JOIN Customers c ON a.CustomerId = c.CustomerId " +
            "WHERE b.BeneficiaryId = @BeneficiaryId AND b.CustomerId = @CustomerId", conn);
        detailsCmd.Parameters.AddWithValue("@BeneficiaryId", beneficiaryId);
        detailsCmd.Parameters.AddWithValue("@CustomerId", customerId);
        string? targetName = await detailsCmd.ExecuteScalarAsync() as string;

        var cmd = new SqlCommand("DELETE FROM Beneficiaries WHERE BeneficiaryId = @BeneficiaryId AND CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@BeneficiaryId", beneficiaryId);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new BeneficiaryResult(false, "Beneficiary not found or unauthorized.");

        // Send Notification
        if (!string.IsNullOrEmpty(targetName))
        {
            string notifMsg = $"Beneficiary {targetName} has been successfully removed from your profile.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Profile", notifMsg);
        }

        return new BeneficiaryResult(true, "Beneficiary removed successfully.");
    }

    public async Task<List<object>> ListBeneficiariesAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT b.BeneficiaryId, b.Nickname, b.BeneficiaryType, b.BankName, b.IFSCCode, b.IsActive, a.AccountNumber, c.FirstName + ' ' + c.LastName AS BeneficiaryName, b.CreatedAt " +
            "FROM Beneficiaries b " +
            "JOIN Accounts a ON b.BeneficiaryAccountId = a.AccountId " +
            "JOIN Customers c ON a.CustomerId = c.CustomerId " +
            "WHERE b.CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                list.Add(new
                {
                    BeneficiaryId = reader.GetInt32(0),
                    Nickname = reader.IsDBNull(1) ? null : reader.GetString(1),
                    BeneficiaryType = reader.GetString(2),
                    BankName = reader.IsDBNull(3) ? null : reader.GetString(3),
                    IFSCCode = reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsActive = reader.GetBoolean(5),
                    AccountNumber = reader.GetString(6),
                    BeneficiaryName = reader.GetString(7),
                    CreatedAt = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8)
                });
            }
        }
        return list;
    }

    public async Task<BeneficiaryResult> UpdateNicknameAsync(int customerId, int beneficiaryId, string nickname)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Beneficiaries SET Nickname = @Nickname WHERE BeneficiaryId = @BeneficiaryId AND CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@Nickname", nickname);
        cmd.Parameters.AddWithValue("@BeneficiaryId", beneficiaryId);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new BeneficiaryResult(false, "Beneficiary not found or unauthorized.");
        return new BeneficiaryResult(true, "Beneficiary nickname updated successfully.");
    }

    public async Task<BeneficiaryResult> UpdateStatusAsync(int customerId, int beneficiaryId, bool isActive)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Beneficiaries SET IsActive = @IsActive WHERE BeneficiaryId = @BeneficiaryId AND CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@IsActive", isActive);
        cmd.Parameters.AddWithValue("@BeneficiaryId", beneficiaryId);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new BeneficiaryResult(false, "Beneficiary not found or unauthorized.");
        return new BeneficiaryResult(true, $"Beneficiary status successfully updated to {(isActive ? "Active" : "Inactive")}.");
    }

    public async Task<BranchDetailsDto?> GetBranchByIFSCAsync(string ifscCode)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT BranchName, City, State FROM Branches WHERE IFSCCode = @IFSC AND IsActive = 1", conn);
        cmd.Parameters.AddWithValue("@IFSC", ifscCode);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new BranchDetailsDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2)
            );
        }
        return null;
    }
}

public record BranchDetailsDto(string BranchName, string City, string State);

