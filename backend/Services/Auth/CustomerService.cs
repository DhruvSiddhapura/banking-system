using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Auth;

public record CustomerResult(bool Success, string Message, int? CustomerId = null);

public class CustomerService
{
    private readonly DbConnection _db;

    public CustomerService(DbConnection db)
    {
        _db = db;
    }

    public async Task<CustomerResult> CreateCustomerAsync(string firstName, string lastName, string? gender, DateTime dob, string email, string phone, string customerType = "Individual")
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Check duplicates: email or phone
        var duplicateCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE Email = @Email OR Phone = @Phone", conn);
        duplicateCmd.Parameters.AddWithValue("@Email", email);
        duplicateCmd.Parameters.AddWithValue("@Phone", phone);

        if ((int)(await duplicateCmd.ExecuteScalarAsync() ?? 0) > 0)
        {
            return new CustomerResult(false, "A customer with the same email or phone number already exists.");
        }

        // Generate unique CustomerNumber (e.g. CUST + 6 random digits)
        string customerNumber;
        bool isUnique = false;
        var rng = new Random();
        do
        {
            customerNumber = "CUST" + rng.Next(100000, 999999);
            var uniqueCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE CustomerNumber = @CustNum", conn);
            uniqueCmd.Parameters.AddWithValue("@CustNum", customerNumber);
            isUnique = (int)(await uniqueCmd.ExecuteScalarAsync() ?? 0) == 0;
        } while (!isUnique);

        // Insert Customer record (enforces KYC default = 'Pending')
        var cmd = new SqlCommand(
            "INSERT INTO Customers (CustomerNumber, FirstName, LastName, Gender, DOB, Email, Phone, CustomerType, KYCStatus, IsActive, CreatedAt) " +
            "VALUES (@CustomerNumber, @FirstName, @LastName, @Gender, @DOB, @Email, @Phone, @CustomerType, 'Pending', 1, SYSUTCDATETIME()); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@CustomerNumber", customerNumber);
        cmd.Parameters.AddWithValue("@FirstName", firstName);
        cmd.Parameters.AddWithValue("@LastName", lastName);
        cmd.Parameters.AddWithValue("@Gender", (object?)gender ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DOB", dob);
        cmd.Parameters.AddWithValue("@Email", email);
        cmd.Parameters.AddWithValue("@Phone", phone);
        cmd.Parameters.AddWithValue("@CustomerType", customerType);

        var customerId = (int)await cmd.ExecuteScalarAsync()!;
        return new CustomerResult(true, $"Customer created successfully with Customer Number: {customerNumber}.", customerId);
    }

    public async Task<CustomerResult> UpdateCustomerAsync(int customerId, string firstName, string lastName, string? gender, DateTime dob, string email, string phone, string kycStatus)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Verify duplicates on update
        var duplicateCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE (Email = @Email OR Phone = @Phone) AND CustomerId <> @CustomerId", conn);
        duplicateCmd.Parameters.AddWithValue("@Email", email);
        duplicateCmd.Parameters.AddWithValue("@Phone", phone);
        duplicateCmd.Parameters.AddWithValue("@CustomerId", customerId);

        if ((int)(await duplicateCmd.ExecuteScalarAsync() ?? 0) > 0)
        {
            return new CustomerResult(false, "Another customer with this email or phone number already exists.");
        }

        var cmd = new SqlCommand(
            "UPDATE Customers SET FirstName = @FirstName, LastName = @LastName, Gender = @Gender, DOB = @DOB, Email = @Email, " +
            "Phone = @Phone, KYCStatus = @KYCStatus, UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@FirstName", firstName);
        cmd.Parameters.AddWithValue("@LastName", lastName);
        cmd.Parameters.AddWithValue("@Gender", (object?)gender ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@DOB", dob);
        cmd.Parameters.AddWithValue("@Email", email);
        cmd.Parameters.AddWithValue("@Phone", phone);
        cmd.Parameters.AddWithValue("@KYCStatus", kycStatus);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CustomerResult(false, "Customer not found.");
        return new CustomerResult(true, "Customer details updated successfully.");
    }

    public async Task<object?> GetCustomerDetailsAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get details
        var cmd = new SqlCommand(
            "SELECT CustomerId, CustomerNumber, FirstName, LastName, Gender, DOB, Email, Phone, CustomerType, KYCStatus, PhotoUrl, IsActive, CreatedAt, " +
            "PanNumber, AadhaarNumber, DrivingLicenceNumber, PassportNumber " +
            "FROM Customers WHERE CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        object? customer = null;
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                customer = new
                {
                    CustomerId = reader.GetInt32(0),
                    CustomerNumber = reader.GetString(1),
                    FirstName = reader.GetString(2),
                    LastName = reader.GetString(3),
                    Gender = reader.IsDBNull(4) ? null : reader.GetString(4),
                    DOB = reader.GetDateTime(5),
                    Email = reader.GetString(6),
                    Phone = reader.GetString(7),
                    CustomerType = reader.GetString(8),
                    KYCStatus = reader.GetString(9),
                    PhotoUrl = reader.IsDBNull(10) ? null : reader.GetString(10),
                    IsActive = reader.GetBoolean(11),
                    CreatedAt = reader.GetDateTime(12),
                    PanNumber = reader.IsDBNull(13) ? null : reader.GetString(13),
                    AadhaarNumber = reader.IsDBNull(14) ? null : reader.GetString(14),
                    DrivingLicenceNumber = reader.IsDBNull(15) ? null : reader.GetString(15),
                    PassportNumber = reader.IsDBNull(16) ? null : reader.GetString(16)
                };
            }
        }
        return customer;
    }

    public async Task<List<object>> SearchCustomersAsync(string query)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT CustomerId, CustomerNumber, FirstName, LastName, Email, Phone, KYCStatus, IsActive " +
            "FROM Customers WHERE CustomerNumber LIKE @Query OR Email LIKE @Query OR FirstName LIKE @Query OR LastName LIKE @Query", conn);
        cmd.Parameters.AddWithValue("@Query", $"%{query}%");

        var customers = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                customers.Add(new
                {
                    CustomerId = reader.GetInt32(0),
                    CustomerNumber = reader.GetString(1),
                    FirstName = reader.GetString(2),
                    LastName = reader.GetString(3),
                    Email = reader.GetString(4),
                    Phone = reader.GetString(5),
                    KYCStatus = reader.GetString(6),
                    IsActive = reader.GetBoolean(7)
                });
            }
        }
        return customers;
    }

    public async Task<List<object>> ListAllCustomersAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT CustomerId, CustomerNumber, FirstName, LastName, Email, Phone, KYCStatus, IsActive FROM Customers", conn);
        var customers = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                customers.Add(new
                {
                    CustomerId = reader.GetInt32(0),
                    CustomerNumber = reader.GetString(1),
                    FirstName = reader.GetString(2),
                    LastName = reader.GetString(3),
                    Email = reader.GetString(4),
                    Phone = reader.GetString(5),
                    KYCStatus = reader.GetString(6),
                    IsActive = reader.GetBoolean(7)
                });
            }
        }
        return customers;
    }

    public async Task<CustomerResult> AddOrUpdateAddressAsync(int customerId, string line1, string? line2, string city, string state, string postalCode, string country, bool isPrimary = true)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var transaction = conn.BeginTransaction();
        try
        {
            // Check if a primary address already exists
            var checkPrimary = new SqlCommand("SELECT TOP 1 AddressId FROM CustomerAddresses WHERE CustomerId = @CustomerId AND IsPrimary = 1", conn, transaction);
            checkPrimary.Parameters.AddWithValue("@CustomerId", customerId);
            var primaryIdObj = await checkPrimary.ExecuteScalarAsync();

            if (primaryIdObj != null)
            {
                // UPDATE the existing primary address
                var cmd = new SqlCommand(
                    "UPDATE CustomerAddresses SET AddressLine1 = @Line1, AddressLine2 = @Line2, City = @City, State = @State, PostalCode = @PostalCode, Country = @Country " +
                    "WHERE AddressId = @AddressId", conn, transaction);
                cmd.Parameters.AddWithValue("@AddressId", (int)primaryIdObj);
                cmd.Parameters.AddWithValue("@Line1", line1);
                cmd.Parameters.AddWithValue("@Line2", (object?)line2 ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@City", city);
                cmd.Parameters.AddWithValue("@State", state);
                cmd.Parameters.AddWithValue("@PostalCode", postalCode);
                cmd.Parameters.AddWithValue("@Country", country);
                await cmd.ExecuteNonQueryAsync();
            }
            else
            {
                // If primary, set all other addresses for this customer to non-primary
                if (isPrimary)
                {
                    var resetPrimary = new SqlCommand("UPDATE CustomerAddresses SET IsPrimary = 0 WHERE CustomerId = @CustomerId", conn, transaction);
                    resetPrimary.Parameters.AddWithValue("@CustomerId", customerId);
                    await resetPrimary.ExecuteNonQueryAsync();
                }

                // Insert new address
                var cmd = new SqlCommand(
                    "INSERT INTO CustomerAddresses (CustomerId, AddressLine1, AddressLine2, City, State, PostalCode, Country, IsPrimary) " +
                    "VALUES (@CustomerId, @Line1, @Line2, @City, @State, @PostalCode, @Country, @IsPrimary)", conn, transaction);
                cmd.Parameters.AddWithValue("@CustomerId", customerId);
                cmd.Parameters.AddWithValue("@Line1", line1);
                cmd.Parameters.AddWithValue("@Line2", (object?)line2 ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@City", city);
                cmd.Parameters.AddWithValue("@State", state);
                cmd.Parameters.AddWithValue("@PostalCode", postalCode);
                cmd.Parameters.AddWithValue("@Country", country);
                cmd.Parameters.AddWithValue("@IsPrimary", isPrimary);

                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            // Send Notification
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Profile", "Your primary profile address has been successfully updated.");

            return new CustomerResult(true, "Address successfully added/updated.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CustomerResult(false, "Failed to update address: " + ex.Message);
        }
    }

    public async Task<CustomerResult> AddNomineeAsync(int customerId, string nomineeName, string? relationship, int? accountId, bool isPrimary = false)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var transaction = conn.BeginTransaction();
        try
        {
            // Enforce max 2 nominees per account
            if (accountId.HasValue)
            {
                var checkCount = new SqlCommand("SELECT COUNT(1) FROM CustomerNominees WHERE AccountId = @AccountId", conn, transaction);
                checkCount.Parameters.AddWithValue("@AccountId", accountId.Value);
                if ((int)(await checkCount.ExecuteScalarAsync() ?? 0) >= 2)
                {
                    return new CustomerResult(false, "An account can only have up to two nominees. No more than two nominees can be assigned per account.");
                }
            }

            // Enforce max 1 primary nominee per customer (Rule 15.3 check in app as well)
            if (isPrimary)
            {
                var checkPrimary = new SqlCommand("SELECT COUNT(1) FROM CustomerNominees WHERE CustomerId = @CustomerId AND IsPrimary = 1", conn, transaction);
                checkPrimary.Parameters.AddWithValue("@CustomerId", customerId);
                if ((int)(await checkPrimary.ExecuteScalarAsync() ?? 0) > 0)
                {
                    return new CustomerResult(false, "A customer can only have one primary nominee. Update existing nominee or add as non-primary.");
                }
            }

            var cmd = new SqlCommand(
                "INSERT INTO CustomerNominees (CustomerId, NomineeName, Relationship, IsPrimary, AccountId) " +
                "VALUES (@CustomerId, @NomineeName, @Relationship, @IsPrimary, @AccountId)", conn, transaction);
            cmd.Parameters.AddWithValue("@CustomerId", customerId);
            cmd.Parameters.AddWithValue("@NomineeName", nomineeName);
            cmd.Parameters.AddWithValue("@Relationship", (object?)relationship ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsPrimary", isPrimary);
            cmd.Parameters.AddWithValue("@AccountId", (object?)accountId ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            return new CustomerResult(true, "Nominee added successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CustomerResult(false, "Failed to add nominee: " + ex.Message);
        }
    }

    public async Task<CustomerResult> SetStatusAsync(int customerId, bool isActive)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Customers SET IsActive = @IsActive, UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@IsActive", isActive);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CustomerResult(false, "Customer not found.");
        return new CustomerResult(true, $"Customer status updated to {(isActive ? "Active" : "Inactive")}.");
    }

    public async Task<CustomerResult> UploadPhotoAsync(int customerId, string photoUrl)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Customers SET PhotoUrl = @PhotoUrl, UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn);
        cmd.Parameters.AddWithValue("@PhotoUrl", photoUrl);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CustomerResult(false, "Customer not found.");
        return new CustomerResult(true, "Photo URL successfully updated.");
    }

    public async Task<List<object>> GetAddressesAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT AddressId, AddressLine1, AddressLine2, City, State, PostalCode, Country, IsPrimary FROM CustomerAddresses WHERE CustomerId = @CustId", conn);
        cmd.Parameters.AddWithValue("@CustId", customerId);
        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new {
                AddressId = reader.GetInt32(0),
                AddressLine1 = reader.GetString(1),
                AddressLine2 = reader.IsDBNull(2) ? null : reader.GetString(2),
                City = reader.GetString(3),
                State = reader.GetString(4),
                PostalCode = reader.GetString(5),
                Country = reader.GetString(6),
                IsPrimary = reader.GetBoolean(7)
            });
        }
        return list;
    }

    public async Task<List<object>> GetNomineesAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("SELECT NomineeId, NomineeName, Relationship, IsPrimary, AccountId FROM CustomerNominees WHERE CustomerId = @CustId", conn);
        cmd.Parameters.AddWithValue("@CustId", customerId);
        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new {
                NomineeId = reader.GetInt32(0),
                NomineeName = reader.GetString(1),
                Relationship = reader.IsDBNull(2) ? null : reader.GetString(2),
                IsPrimary = reader.GetBoolean(3),
                AccountId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4)
            });
        }
        return list;
    }

    public async Task<CustomerResult> SetPrimaryNomineeAsync(int customerId, int nomineeId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        using var trans = conn.BeginTransaction();
        try
        {
            var reset = new SqlCommand("UPDATE CustomerNominees SET IsPrimary = 0 WHERE CustomerId = @CustId", conn, trans);
            reset.Parameters.AddWithValue("@CustId", customerId);
            await reset.ExecuteNonQueryAsync();

            var update = new SqlCommand("UPDATE CustomerNominees SET IsPrimary = 1 WHERE NomineeId = @NomineeId AND CustomerId = @CustId", conn, trans);
            update.Parameters.AddWithValue("@NomineeId", nomineeId);
            update.Parameters.AddWithValue("@CustId", customerId);
            int rows = await update.ExecuteNonQueryAsync();

            await trans.CommitAsync();
            if (rows == 0) return new CustomerResult(false, "Nominee not found.");
            return new CustomerResult(true, "Primary nominee status successfully updated.");
        }
        catch (Exception ex)
        {
            await trans.RollbackAsync();
            return new CustomerResult(false, ex.Message);
        }
    }

    public async Task<CustomerResult> DeleteNomineeAsync(int customerId, int nomineeId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("DELETE FROM CustomerNominees WHERE NomineeId = @NomineeId AND CustomerId = @CustId", conn);
        cmd.Parameters.AddWithValue("@NomineeId", nomineeId);
        cmd.Parameters.AddWithValue("@CustId", customerId);
        int rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CustomerResult(false, "Nominee not found.");
        return new CustomerResult(true, "Nominee successfully removed.");
    }

    public async Task<CustomerResult> DeleteAddressAsync(int customerId, int addressId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();
        var cmd = new SqlCommand("DELETE FROM CustomerAddresses WHERE AddressId = @AddrId AND CustomerId = @CustId", conn);
        cmd.Parameters.AddWithValue("@AddrId", addressId);
        cmd.Parameters.AddWithValue("@CustId", customerId);
        int rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CustomerResult(false, "Address not found.");
        return new CustomerResult(true, "Address successfully deleted.");
    }

    public async Task<object?> GetAccountOpeningApplicationByCustomerIdAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT a.ApplicationId, a.ApplicationNumber, a.RequestedAccountType, a.InitialDeposit, a.Currency, " +
            "a.KycStatus, a.AccountStatus, a.OverallStatus, a.SubmittedAt, " +
            "a.KycRejectionReason, a.AccountRejectionReason, " +
            "c.PanNumber, c.AadhaarNumber, c.DrivingLicenceNumber, c.PassportNumber " +
            "FROM AccountOpeningApplications a " +
            "JOIN Customers c ON a.CustomerId = c.CustomerId " +
            "WHERE a.CustomerId = @CustomerId " +
            "ORDER BY a.ApplicationId DESC", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                ApplicationId = reader.GetInt32(0),
                ApplicationNumber = reader.GetString(1),
                RequestedAccountType = reader.GetString(2),
                InitialDeposit = reader.GetDecimal(3),
                Currency = reader.GetString(4),
                KycStatus = reader.GetString(5),
                AccountStatus = reader.GetString(6),
                OverallStatus = reader.GetString(7),
                SubmittedAt = reader.GetDateTime(8),
                KycRejectionReason = reader.IsDBNull(9) ? null : reader.GetString(9),
                AccountRejectionReason = reader.IsDBNull(10) ? null : reader.GetString(10),
                PanNumber = reader.IsDBNull(11) ? null : reader.GetString(11),
                AadhaarNumber = reader.IsDBNull(12) ? null : reader.GetString(12),
                DrivingLicenceNumber = reader.IsDBNull(13) ? null : reader.GetString(13),
                PassportNumber = reader.IsDBNull(14) ? null : reader.GetString(14)
            };
        }
        return null;
    }

    public async Task<CustomerResult> ResubmitApplicationAsync(
        int customerId,
        string panNumber,
        string aadhaarNumber,
        string? drivingLicenceNumber,
        string? passportNumber
    )
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Update customer document numbers and reset KYCStatus
            var custCmd = new SqlCommand(
                "UPDATE Customers SET PanNumber = @Pan, AadhaarNumber = @Aadhaar, DrivingLicenceNumber = @DL, PassportNumber = @Passport, " +
                "KYCStatus = 'Pending', UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn, transaction);
            custCmd.Parameters.AddWithValue("@Pan", panNumber);
            custCmd.Parameters.AddWithValue("@Aadhaar", aadhaarNumber);
            custCmd.Parameters.AddWithValue("@DL", (object?)drivingLicenceNumber ?? DBNull.Value);
            custCmd.Parameters.AddWithValue("@Passport", (object?)passportNumber ?? DBNull.Value);
            custCmd.Parameters.AddWithValue("@CustomerId", customerId);
            await custCmd.ExecuteNonQueryAsync();

            // 2. Update Application Statuses
            var appCmd = new SqlCommand(
                "UPDATE AccountOpeningApplications SET KycStatus = 'Pending', AccountStatus = 'Pending', OverallStatus = 'UnderReview', " +
                "KycRejectionReason = NULL, AccountRejectionReason = NULL, SubmittedAt = SYSUTCDATETIME() " +
                "WHERE CustomerId = @CustomerId", conn, transaction);
            appCmd.Parameters.AddWithValue("@CustomerId", customerId);
            int rows = await appCmd.ExecuteNonQueryAsync();

            if (rows == 0)
            {
                // If application doesn't exist, create it (sanity fallback)
                var rng = new Random();
                string appNumber = "ATB-APP-" + DateTime.UtcNow.Year + "-" + rng.Next(100000, 999999);
                var insertCmd = new SqlCommand(
                    "INSERT INTO AccountOpeningApplications (ApplicationNumber, CustomerId, RequestedAccountType, InitialDeposit, Currency, KycStatus, AccountStatus, OverallStatus) " +
                    "VALUES (@AppNum, @CustomerId, 'Savings', 100.00, 'INR', 'Pending', 'Pending', 'UnderReview')", conn, transaction);
                insertCmd.Parameters.AddWithValue("@AppNum", appNumber);
                insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
                await insertCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            // Notify admin
            await ServiceManager.Notification.SendNotificationToAdminsAsync("KYCResubmitted", $"Customer ID {customerId} has resubmitted their account-opening application.");

            return new CustomerResult(true, "Application resubmitted successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CustomerResult(false, "Failed to resubmit application: " + ex.Message);
        }
    }
}
