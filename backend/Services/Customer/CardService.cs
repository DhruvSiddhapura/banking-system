using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;

namespace asp.Services.Customer;

public record CardResult(bool Success, string Message, int? CardId = null, string? TransactionNumber = null);

public class CardService
{
    private readonly DbConnection _db;

    public CardService(DbConnection db)
    {
        _db = db;
    }

    public async Task<CardResult> IssueCardAsync(int? accountId, int? customerId, string cardHolderName, string pin, string cardType, decimal? dailyLimit = null)
    {
        if (cardType == "Credit")
        {
            return new CardResult(false, "Credit cards cannot be issued directly. Please apply for a credit facility first.");
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        int targetAccountId = accountId ?? 0;
        if (targetAccountId == 0 && customerId.HasValue)
        {
            // Auto-resolve account: Savings or Current active account with no active debit card
            var resolveCmd = new SqlCommand(
                "SELECT TOP 1 AccountId FROM Accounts " +
                "WHERE CustomerId = @CustomerId " +
                "  AND Status = 'Active' " +
                "  AND AccountType IN ('Savings', 'Current') " +
                "  AND AccountId NOT IN (SELECT AccountId FROM Cards WHERE CardType = 'Debit' AND Status = 'Active')", conn);
            resolveCmd.Parameters.AddWithValue("@CustomerId", customerId.Value);
            var resObj = await resolveCmd.ExecuteScalarAsync();
            if (resObj != null)
            {
                targetAccountId = Convert.ToInt32(resObj);
            }
        }

        if (targetAccountId == 0)
        {
            return new CardResult(false, "No eligible active Checking (Current) or Savings account without an active debit card was found.");
        }

        // Check account exists and is Active
        var accCmd = new SqlCommand("SELECT Status, AccountType FROM Accounts WHERE AccountId = @AccountId", conn);
        accCmd.Parameters.AddWithValue("@AccountId", targetAccountId);
        string? accStatus = null;
        string? accType = null;
        using (var reader = await accCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                accStatus = reader.GetString(0);
                accType = reader.GetString(1);
            }
        }

        if (accStatus == null) return new CardResult(false, "Account not found.");
        if (accStatus != "Active") return new CardResult(false, "Cards can only be issued for Active accounts.");
        if (accType == "FD") return new CardResult(false, "Fixed Deposit accounts do not support debit cards.");

        // Check active debit card count (max 3 virtual debit cards per account)
        var countCmd = new SqlCommand(
            "SELECT COUNT(1) FROM Cards WHERE AccountId = @AccountId AND CardType = 'Debit' AND Status = 'Active'", conn);
        countCmd.Parameters.AddWithValue("@AccountId", targetAccountId);
        int activeDebitCount = (int)(await countCmd.ExecuteScalarAsync() ?? 0);
        if (activeDebitCount >= 3)
        {
            return new CardResult(false, "Maximum limit of 3 active virtual debit cards has been reached for this account.");
        }

        // Generate full card number (mock), starting with 4
        var rng = new Random();
        var rawCardNum = "4" + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999);
        var maskedCardNum = rawCardNum.Substring(0, 4) + "-xxxx-xxxx-" + rawCardNum.Substring(12, 4);

        // Expiry Date (5 years in the future)
        var expiryDate = DateTime.UtcNow.AddYears(5).Date;

        // Hash PIN
        var pinHash = PasswordHasher.HashPassword(pin);

        var cmd = new SqlCommand(
            "INSERT INTO Cards (AccountId, CardNumberMasked, CardHolderName, ExpiryDate, PinHash, DailyLimit, Status, IssuedDate, CardType, CreditLimit, OutstandingBalance) " +
            "VALUES (@AccountId, @CardNumberMasked, @CardHolderName, @ExpiryDate, @PinHash, @DailyLimit, 'Active', SYSUTCDATETIME(), 'Debit', 0, 0); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@AccountId", targetAccountId);
        cmd.Parameters.AddWithValue("@CardNumberMasked", maskedCardNum);
        cmd.Parameters.AddWithValue("@CardHolderName", cardHolderName);
        cmd.Parameters.AddWithValue("@ExpiryDate", expiryDate);
        cmd.Parameters.AddWithValue("@PinHash", pinHash);
        cmd.Parameters.AddWithValue("@DailyLimit", (object?)dailyLimit ?? DBNull.Value);

        var cardId = (int)await cmd.ExecuteScalarAsync()!;

        // Send Notification
        var custCmd = new SqlCommand("SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId", conn);
        custCmd.Parameters.AddWithValue("@AccountId", targetAccountId);
        int actualCustomerId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);
        
        string last4 = maskedCardNum.Length >= 4 ? maskedCardNum.Substring(maskedCardNum.Length - 4) : "";
        string notifMsg = $"A new Debit card ending in {last4} has been successfully issued for your account.";
        await ServiceManager.Notification.SendNotificationToCustomerAsync(actualCustomerId, "Card", notifMsg);

        return new CardResult(true, $"Card issued successfully. Masked Card Number: {maskedCardNum}", cardId);
    }

    public async Task<CardResult> UpdateStatusAsync(int cardId, string status, string? blockedBy = null)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Fetch card details for notification
        var detailsCmd = new SqlCommand(
            "SELECT c.CardNumberMasked, c.CardType, acc.CustomerId FROM Cards c " +
            "JOIN Accounts acc ON c.AccountId = acc.AccountId WHERE c.CardId = @CardId", conn);
        detailsCmd.Parameters.AddWithValue("@CardId", cardId);

        string? cardNum = null;
        string? cardType = null;
        int customerId = 0;

        using (var reader = await detailsCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                cardNum = reader.GetString(0);
                cardType = reader.GetString(1);
                customerId = reader.GetInt32(2);
            }
        }

        SqlCommand cmd;
        if (status == "Blocked")
        {
            cmd = new SqlCommand("UPDATE Cards SET Status = @Status, BlockedBy = @BlockedBy WHERE CardId = @CardId", conn);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@BlockedBy", (object?)blockedBy ?? "User");
            cmd.Parameters.AddWithValue("@CardId", cardId);
        }
        else if (status == "Active")
        {
            cmd = new SqlCommand("UPDATE Cards SET Status = @Status, BlockedBy = NULL WHERE CardId = @CardId", conn);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@CardId", cardId);
        }
        else
        {
            cmd = new SqlCommand("UPDATE Cards SET Status = @Status WHERE CardId = @CardId", conn);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@CardId", cardId);
        }

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return new CardResult(false, "Card not found.");

        // Send Notification
        string last4 = cardNum != null && cardNum.Length >= 4 ? cardNum.Substring(cardNum.Length - 4) : "";
        string notifMsg = "";
        if (status == "Blocked")
        {
            if (blockedBy == "AdminRequest")
            {
                notifMsg = $"An unblock request for your card ending in {last4} has been submitted to the admin.";
                
                // Notify Admins
                await ServiceManager.Notification.SendNotificationToAdminsAsync("CardUnblockRequest", $"New Card Unblock request submitted for card ending in {last4}.");
            }
            else
            {
                notifMsg = $"Your card ending in {last4} has been blocked by {(blockedBy == "Admin" ? "the administrator" : "you")}.";
            }
        }
        else if (status == "Active")
        {
            notifMsg = $"Your card ending in {last4} is now Active and ready for use.";
        }
        else if (status == "Replaced")
        {
            notifMsg = $"Your card ending in {last4} replacement request has been registered.";
            
            // Notify Admins
            await ServiceManager.Notification.SendNotificationToAdminsAsync("CardReplacementRequest", $"New Card Replacement request submitted for card ending in {last4}.");
        }
        else
        {
            notifMsg = $"Your card ending in {last4} status has been updated to {status}.";
        }

        if (customerId > 0 && !string.IsNullOrEmpty(notifMsg))
        {
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);
        }

        return new CardResult(true, $"Card status updated to '{status}'.");
    }

    public async Task<CardResult> ChangePinAsync(int cardId, string oldPin, string newPin)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var getPinCmd = new SqlCommand("SELECT PinHash FROM Cards WHERE CardId = @CardId", conn);
        getPinCmd.Parameters.AddWithValue("@CardId", cardId);
        var currentPinHash = await getPinCmd.ExecuteScalarAsync() as string;

        if (currentPinHash == null) return new CardResult(false, "Card not found.");

        if (!PasswordHasher.VerifyPassword(oldPin, currentPinHash))
        {
            return new CardResult(false, "Invalid current PIN.");
        }

        var newPinHash = PasswordHasher.HashPassword(newPin);
        var updateCmd = new SqlCommand("UPDATE Cards SET PinHash = @PinHash WHERE CardId = @CardId", conn);
        updateCmd.Parameters.AddWithValue("@PinHash", newPinHash);
        updateCmd.Parameters.AddWithValue("@CardId", cardId);
        await updateCmd.ExecuteNonQueryAsync();

        return new CardResult(true, "PIN updated successfully.");
    }

    public async Task<object?> GetCardDetailsAsync(int cardId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT c.CardId, c.AccountId, c.CardNumberMasked, c.CardHolderName, c.ExpiryDate, c.DailyLimit, c.Status, c.IssuedDate, c.CardType, " +
            "COALESCE(cf.TotalLimit, c.CreditLimit) AS CreditLimit, " +
            "COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, " +
            "c.BlockedBy, c.FacilityId " +
            "FROM Cards c " +
            "LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId " +
            "WHERE c.CardId = @CardId", conn);
        cmd.Parameters.AddWithValue("@CardId", cardId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var expiry = reader.GetDateTime(4);
            var dbStatus = reader.GetString(6);
            
            // Rule 15.7: A card past its Expiry Date is treated as inactive automatically
            var isExpired = expiry < DateTime.UtcNow.Date;
            var effectiveStatus = isExpired ? "Expired" : dbStatus;

            return new
            {
                CardId = reader.GetInt32(0),
                AccountId = reader.GetInt32(1),
                CardNumberMasked = reader.GetString(2),
                CardHolderName = reader.GetString(3),
                ExpiryDate = expiry,
                DailyLimit = reader.IsDBNull(5) ? null : (decimal?)reader.GetDecimal(5),
                Status = effectiveStatus,
                IsExpired = isExpired,
                IssuedDate = reader.GetDateTime(7),
                CardType = reader.GetString(8),
                CreditLimit = reader.IsDBNull(9) ? 0m : reader.GetDecimal(9),
                OutstandingBalance = reader.IsDBNull(10) ? 0m : reader.GetDecimal(10),
                BlockedBy = reader.IsDBNull(11) ? null : reader.GetString(11),
                FacilityId = reader.IsDBNull(12) ? null : (int?)reader.GetInt32(12)
            };
        }
        return null;
    }

    public async Task<List<object>> ListAccountCardsAsync(int accountId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT c.CardId, c.CardNumberMasked, c.CardHolderName, c.ExpiryDate, c.DailyLimit, c.Status, c.CardType, " +
            "COALESCE(cf.TotalLimit, c.CreditLimit) AS CreditLimit, " +
            "COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, " +
            "c.BlockedBy, c.FacilityId " +
            "FROM Cards c " +
            "LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId " +
            "WHERE c.AccountId = @AccountId ORDER BY c.IssuedDate DESC", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var expiry = reader.GetDateTime(3);
                var dbStatus = reader.GetString(5);
                var isExpired = expiry < DateTime.UtcNow.Date;
                var effectiveStatus = isExpired ? "Expired" : dbStatus;

                list.Add(new
                {
                    CardId = reader.GetInt32(0),
                    CardNumberMasked = reader.GetString(1),
                    CardHolderName = reader.GetString(2),
                    ExpiryDate = expiry,
                    DailyLimit = reader.IsDBNull(4) ? null : (decimal?)reader.GetDecimal(4),
                    Status = effectiveStatus,
                    CardType = reader.GetString(6),
                    CreditLimit = reader.IsDBNull(7) ? 0m : reader.GetDecimal(7),
                    OutstandingBalance = reader.IsDBNull(8) ? 0m : reader.GetDecimal(8),
                    BlockedBy = reader.IsDBNull(9) ? null : reader.GetString(9),
                    FacilityId = reader.IsDBNull(10) ? null : (int?)reader.GetInt32(10)
                });
            }
        }
        return list;
    }

    public async Task<CardResult> PayBillAsync(int cardId, int sourceAccountId, decimal amount)
    {
        if (amount <= 0) return new CardResult(false, "Payment amount must be greater than zero.");

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Get Card details
        var cardCmd = new SqlCommand(
            "SELECT c.CardType, COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, c.CardNumberMasked, c.FacilityId " +
            "FROM Cards c LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId WHERE c.CardId = @CardId", conn);
        cardCmd.Parameters.AddWithValue("@CardId", cardId);
        string? cardType = null;
        decimal outstanding = 0;
        string? cardNum = null;
        int? facilityId = null;
        using (var reader = await cardCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                cardType = reader.GetString(0);
                outstanding = reader.GetDecimal(1);
                cardNum = reader.GetString(2);
                facilityId = reader.IsDBNull(3) ? null : (int?)reader.GetInt32(3);
            }
        }

        if (cardType == null) return new CardResult(false, "Card not found.");
        if (cardType != "Credit") return new CardResult(false, "Bill payment is only applicable for Credit Cards.");
        if (amount > outstanding) return new CardResult(false, $"Payment amount exceeds outstanding balance of \u20B9{outstanding:N2}.");

        // 2. Check source account balance and status
        var accCmd = new SqlCommand("SELECT Balance, Status FROM Accounts WHERE AccountId = @AccountId", conn);
        accCmd.Parameters.AddWithValue("@AccountId", sourceAccountId);
        decimal balance = 0;
        string? status = null;
        using (var reader = await accCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                balance = reader.GetDecimal(0);
                status = reader.GetString(1);
            }
        }

        if (status == null) return new CardResult(false, "Source account not found.");
        if (status != "Active") return new CardResult(false, $"Source account is not active (Status: {status}). Payment blocked.");
        if (balance < amount) return new CardResult(false, "Insufficient funds in source account.");

        var transNo = "TXN-CCPAY-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        using var transaction = conn.BeginTransaction();
        try
        {
            // Deduct from source account
            var deductCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
            deductCmd.Parameters.AddWithValue("@Amount", amount);
            deductCmd.Parameters.AddWithValue("@AccountId", sourceAccountId);
            await deductCmd.ExecuteNonQueryAsync();

            // Deduct outstanding balance
            if (facilityId.HasValue)
            {
                var payCmd = new SqlCommand(
                    "UPDATE CreditFacilities SET OutstandingBalance = OutstandingBalance - @Amount, AvailableLimit = AvailableLimit + @Amount " +
                    "WHERE FacilityId = @FacilityId", conn, transaction);
                payCmd.Parameters.AddWithValue("@Amount", amount);
                payCmd.Parameters.AddWithValue("@FacilityId", facilityId.Value);
                await payCmd.ExecuteNonQueryAsync();
            }
            else
            {
                var payCmd = new SqlCommand("UPDATE Cards SET OutstandingBalance = OutstandingBalance - @Amount WHERE CardId = @CardId", conn, transaction);
                payCmd.Parameters.AddWithValue("@Amount", amount);
                payCmd.Parameters.AddWithValue("@CardId", cardId);
                await payCmd.ExecuteNonQueryAsync();
            }

            // Insert Transaction record
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@AccountId", sourceAccountId);
            logCmd.Parameters.AddWithValue("@Amount", amount);
            logCmd.Parameters.AddWithValue("@Remarks", $"Credit Card Bill Payment (Card: {cardNum})");
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Send Notification
            var custCmd = new SqlCommand("SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId", conn);
            custCmd.Parameters.AddWithValue("@AccountId", sourceAccountId);
            int customerId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);

            string last4 = cardNum != null && cardNum.Length >= 4 ? cardNum.Substring(cardNum.Length - 4) : "";
            string notifMsg = $"Credit card bill payment of \u20B9{amount:N2} was processed successfully for your card ending in {last4}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);

            return new CardResult(true, "Credit card bill paid successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Payment failed: " + ex.Message);
        }
    }

    public async Task<CardResult> SimulateCardPurchaseAsync(string cardNumberMasked, string pin, decimal amount, string merchant)
    {
        if (amount <= 0) return new CardResult(false, "Purchase amount must be greater than zero.");

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get card details
        var cmd = new SqlCommand(
            "SELECT c.CardId, c.AccountId, c.CardType, c.PinHash, c.ExpiryDate, c.Status, c.DailyLimit, " +
            "COALESCE(cf.TotalLimit, c.CreditLimit) AS CreditLimit, " +
            "COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, " +
            "c.FacilityId " +
            "FROM Cards c LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId " +
            "WHERE c.CardNumberMasked = @CardNumber", conn);
        cmd.Parameters.AddWithValue("@CardNumber", cardNumberMasked);

        int cardId = 0;
        int accountId = 0;
        string? cardType = null;
        string? pinHash = null;
        DateTime expiryDate = DateTime.MinValue;
        string? status = null;
        decimal? dailyLimit = null;
        decimal creditLimit = 0;
        decimal outstanding = 0;
        int? facilityId = null;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                cardId = reader.GetInt32(0);
                accountId = reader.GetInt32(1);
                cardType = reader.GetString(2);
                pinHash = reader.GetString(3);
                expiryDate = reader.GetDateTime(4);
                status = reader.GetString(5);
                dailyLimit = reader.IsDBNull(6) ? null : (decimal?)reader.GetDecimal(6);
                creditLimit = reader.GetDecimal(7);
                outstanding = reader.GetDecimal(8);
                facilityId = reader.IsDBNull(9) ? null : (int?)reader.GetInt32(9);
            }
        }

        if (cardId == 0) return new CardResult(false, "Card not found.");
        if (expiryDate < DateTime.UtcNow.Date) return new CardResult(false, "Card is expired.");
        if (status != "Active") return new CardResult(false, $"Card is not active (Status: {status}).");

        if (!PasswordHasher.VerifyPassword(pin, pinHash!))
        {
            return new CardResult(false, "Invalid Card PIN.");
        }

        if (dailyLimit.HasValue && amount > dailyLimit.Value)
        {
            return new CardResult(false, $"Transaction exceeds daily card limit of \u20B9{dailyLimit.Value:N2}.");
        }

        var transNo = "TXN-CARD-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        if (cardType == "Debit")
        {
            // Verify linked account
            var accCmd = new SqlCommand("SELECT Balance, Status FROM Accounts WHERE AccountId = @AccountId", conn);
            accCmd.Parameters.AddWithValue("@AccountId", accountId);
            decimal balance = 0;
            string? accStatus = null;
            using (var reader = await accCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    balance = reader.GetDecimal(0);
                    accStatus = reader.GetString(1);
                }
            }

            if (accStatus == null) return new CardResult(false, "Linked account not found.");
            if (accStatus != "Active") return new CardResult(false, $"Linked account is not active.");
            if (balance < amount) return new CardResult(false, "Insufficient funds in linked account.");

            using var transaction = conn.BeginTransaction();
            try
            {
                // Deduct balance
                var deductCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
                deductCmd.Parameters.AddWithValue("@Amount", amount);
                deductCmd.Parameters.AddWithValue("@AccountId", accountId);
                await deductCmd.ExecuteNonQueryAsync();

                // Log transaction
                var logCmd = new SqlCommand(
                    "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                    "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
                logCmd.Parameters.AddWithValue("@TransNo", transNo);
                logCmd.Parameters.AddWithValue("@AccountId", accountId);
                logCmd.Parameters.AddWithValue("@Amount", amount);
                logCmd.Parameters.AddWithValue("@Remarks", $"Debit Card purchase at {merchant}");
                await logCmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();

                // Send Notification
                var custCmd = new SqlCommand("SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId", conn);
                custCmd.Parameters.AddWithValue("@AccountId", accountId);
                int customerId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);

                string last4 = cardNumberMasked.Length >= 4 ? cardNumberMasked.Substring(cardNumberMasked.Length - 4) : "";
                string notifMsg = $"Transaction of \u20B9{amount:N2} approved at {merchant} on your Debit card ending in {last4}.";
                await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);

                return new CardResult(true, $"Purchase of \u20B9{amount:N2} at {merchant} approved.", CardId: null, TransactionNumber: transNo);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new CardResult(false, "Purchase failed: " + ex.Message);
            }
        }
        else // Credit Card
        {
            if (outstanding + amount > creditLimit)
            {
                return new CardResult(false, $"Credit limit exceeded. Available credit: \u20B9{(creditLimit - outstanding):N2}.");
            }

            using var transaction = conn.BeginTransaction();
            try
            {
                // Increase outstanding balance
                if (facilityId.HasValue)
                {
                    var chargeCmd = new SqlCommand(
                        "UPDATE CreditFacilities SET OutstandingBalance = OutstandingBalance + @Amount, AvailableLimit = AvailableLimit - @Amount " +
                        "WHERE FacilityId = @FacilityId", conn, transaction);
                    chargeCmd.Parameters.AddWithValue("@Amount", amount);
                    chargeCmd.Parameters.AddWithValue("@FacilityId", facilityId.Value);
                    await chargeCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    var chargeCmd = new SqlCommand("UPDATE Cards SET OutstandingBalance = OutstandingBalance + @Amount WHERE CardId = @CardId", conn, transaction);
                    chargeCmd.Parameters.AddWithValue("@Amount", amount);
                    chargeCmd.Parameters.AddWithValue("@CardId", cardId);
                    await chargeCmd.ExecuteNonQueryAsync();
                }

                // Log transaction
                var logCmd = new SqlCommand(
                    "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                    "VALUES (@TransNo, @AccountId, NULL, 'Withdraw', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
                logCmd.Parameters.AddWithValue("@TransNo", transNo);
                logCmd.Parameters.AddWithValue("@AccountId", accountId);
                logCmd.Parameters.AddWithValue("@Amount", amount);
                logCmd.Parameters.AddWithValue("@Remarks", $"Credit Card charge at {merchant}");
                await logCmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();

                // Send Notification
                var custCmd = new SqlCommand("SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId", conn);
                custCmd.Parameters.AddWithValue("@AccountId", accountId);
                int customerId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);

                string last4 = cardNumberMasked.Length >= 4 ? cardNumberMasked.Substring(cardNumberMasked.Length - 4) : "";
                string notifMsg = $"Transaction of \u20B9{amount:N2} approved at {merchant} on your Credit card ending in {last4}.";
                await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);

                return new CardResult(true, $"Credit Card purchase of \u20B9{amount:N2} at {merchant} approved.", CardId: null, TransactionNumber: transNo);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new CardResult(false, "Purchase failed: " + ex.Message);
            }
        }
    }

    public async Task<CardResult> CardTransferAsync(string cardNumber, string expiryMMYY, string cvv, string pin, string toAccountNumber, decimal amount, string? remarks)
    {
        if (amount <= 0) return new CardResult(false, "Transfer amount must be greater than zero.");

        // Normalize card number: remove dashes, spaces
        string cleanCardNumber = cardNumber.Replace("-", "").Replace(" ", "").Trim();
        if (cleanCardNumber.Length < 12) return new CardResult(false, "Invalid Card Number length.");
        
        string cardNumberMasked = cleanCardNumber.Substring(0, 4) + "-xxxx-xxxx-" + cleanCardNumber.Substring(cleanCardNumber.Length - 4);

        // Parse MM/YY
        int enteredMonth = 0;
        int enteredYear = 0;
        if (!string.IsNullOrEmpty(expiryMMYY) && expiryMMYY.Contains("/"))
        {
            var parts = expiryMMYY.Split('/');
            if (parts.Length == 2 && int.TryParse(parts[0], out enteredMonth) && int.TryParse(parts[1], out enteredYear))
            {
                // Convert YY to YYYY if needed
                if (enteredYear < 100) enteredYear += 2000;
            }
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Get card details
        var cmd = new SqlCommand(
            "SELECT c.CardId, c.AccountId, c.CardType, c.PinHash, c.ExpiryDate, c.Status, c.DailyLimit, " +
            "COALESCE(cf.TotalLimit, c.CreditLimit) AS CreditLimit, " +
            "COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, " +
            "c.FacilityId " +
            "FROM Cards c LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId " +
            "WHERE c.CardNumberMasked = @CardNumber", conn);
        cmd.Parameters.AddWithValue("@CardNumber", cardNumberMasked);

        int cardId = 0;
        int accountId = 0;
        string? cardType = null;
        string? pinHash = null;
        DateTime expiryDate = DateTime.MinValue;
        string? status = null;
        decimal? dailyLimit = null;
        decimal creditLimit = 0;
        decimal outstanding = 0;
        int? facilityId = null;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                cardId = reader.GetInt32(0);
                accountId = reader.GetInt32(1);
                cardType = reader.GetString(2);
                pinHash = reader.GetString(3);
                expiryDate = reader.GetDateTime(4);
                status = reader.GetString(5);
                dailyLimit = reader.IsDBNull(6) ? null : (decimal?)reader.GetDecimal(6);
                creditLimit = reader.GetDecimal(7);
                outstanding = reader.GetDecimal(8);
                facilityId = reader.IsDBNull(9) ? null : (int?)reader.GetInt32(9);
            }
        }

        if (cardId == 0) return new CardResult(false, "Card not found. Please check card number.");
        if (expiryDate < DateTime.UtcNow.Date) return new CardResult(false, "Card is expired.");
        if (status != "Active") return new CardResult(false, $"Card is not active (Status: {status}).");

        // Verify Expiry Date MM/YY matches card details
        if (enteredMonth > 0 && enteredYear > 0)
        {
            if (expiryDate.Month != enteredMonth || expiryDate.Year != enteredYear)
            {
                return new CardResult(false, "Invalid Expiry Date entered.");
            }
        }

        if (!PasswordHasher.VerifyPassword(pin, pinHash!))
        {
            return new CardResult(false, "Invalid Card PIN.");
        }

        if (dailyLimit.HasValue && amount > dailyLimit.Value)
        {
            return new CardResult(false, $"Transaction exceeds daily card limit of \u20B9{dailyLimit.Value:N2}.");
        }

        // Verify recipient account exists
        var destCmd = new SqlCommand("SELECT AccountId, Status, CustomerId, AccountNumber FROM Accounts WHERE AccountNumber = @ToAccountNumber", conn);
        destCmd.Parameters.AddWithValue("@ToAccountNumber", toAccountNumber.Trim());
        int toAccountId = 0;
        string? destStatus = null;
        int destCustomerId = 0;
        string? destAccNum = null;
        using (var reader = await destCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                toAccountId = reader.GetInt32(0);
                destStatus = reader.GetString(1);
                destCustomerId = reader.GetInt32(2);
                destAccNum = reader.GetString(3);
            }
        }

        if (toAccountId == 0) return new CardResult(false, "Recipient account not found.");
        if (destStatus != "Active") return new CardResult(false, "Recipient account is not active.");

        // Check source account balance and status (for Debit cards)
        if (cardType == "Debit")
        {
            var accCmd = new SqlCommand("SELECT Balance, Status FROM Accounts WHERE AccountId = @AccountId", conn);
            accCmd.Parameters.AddWithValue("@AccountId", accountId);
            decimal balance = 0;
            string? accStatus = null;
            using (var reader = await accCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    balance = reader.GetDecimal(0);
                    accStatus = reader.GetString(1);
                }
            }

            if (accStatus == null) return new CardResult(false, "Linked account not found.");
            if (accStatus != "Active") return new CardResult(false, "Linked account is not active.");
            if (balance < amount) return new CardResult(false, "Insufficient funds in linked account.");
        }
        else // Credit Card
        {
            if (outstanding + amount > creditLimit)
            {
                return new CardResult(false, $"Credit limit exceeded. Available credit: \u20B9{(creditLimit - outstanding):N2}.");
            }
        }

        var transNo = "TXN-CARDTRF-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();

        using var transaction = conn.BeginTransaction();
        try
        {
            if (cardType == "Debit")
            {
                // Deduct from sender's linked account
                var deductCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance - @Amount WHERE AccountId = @AccountId", conn, transaction);
                deductCmd.Parameters.AddWithValue("@Amount", amount);
                deductCmd.Parameters.AddWithValue("@AccountId", accountId);
                await deductCmd.ExecuteNonQueryAsync();
            }
            else // Credit Card
            {
                // Increase outstanding balance on sender's credit card
                if (facilityId.HasValue)
                {
                    var chargeCmd = new SqlCommand(
                        "UPDATE CreditFacilities SET OutstandingBalance = OutstandingBalance + @Amount, AvailableLimit = AvailableLimit - @Amount " +
                        "WHERE FacilityId = @FacilityId", conn, transaction);
                    chargeCmd.Parameters.AddWithValue("@Amount", amount);
                    chargeCmd.Parameters.AddWithValue("@FacilityId", facilityId.Value);
                    await chargeCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    var chargeCmd = new SqlCommand("UPDATE Cards SET OutstandingBalance = OutstandingBalance + @Amount WHERE CardId = @CardId", conn, transaction);
                    chargeCmd.Parameters.AddWithValue("@Amount", amount);
                    chargeCmd.Parameters.AddWithValue("@CardId", cardId);
                    await chargeCmd.ExecuteNonQueryAsync();
                }
            }

            // Credit to receiver's account
            var creditCmd = new SqlCommand("UPDATE Accounts SET Balance = Balance + @Amount WHERE AccountId = @ToAccountId", conn, transaction);
            creditCmd.Parameters.AddWithValue("@Amount", amount);
            creditCmd.Parameters.AddWithValue("@ToAccountId", toAccountId);
            await creditCmd.ExecuteNonQueryAsync();

            // Log Transaction (FromAccountId -> ToAccountId)
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, @FromAccountId, @ToAccountId, 'Transfer', @Amount, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@FromAccountId", accountId);
            logCmd.Parameters.AddWithValue("@ToAccountId", toAccountId);
            logCmd.Parameters.AddWithValue("@Amount", amount);
            logCmd.Parameters.AddWithValue("@Remarks", string.IsNullOrEmpty(remarks) ? $"Card Transfer (Card: {cardNumberMasked})" : remarks);
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Notify Sender
            var custCmd = new SqlCommand("SELECT CustomerId FROM Accounts WHERE AccountId = @AccountId", conn);
            custCmd.Parameters.AddWithValue("@AccountId", accountId);
            int customerId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);
            string last4 = cleanCardNumber.Substring(cleanCardNumber.Length - 4);
            string senderMsg = $"Fund transfer of \u20B9{amount:N2} was processed successfully using card ending in {last4} to recipient account {destAccNum}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", senderMsg);

            // Notify Receiver
            string receiverMsg = $"Received fund transfer of \u20B9{amount:N2} to your account {destAccNum} via card payment.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(destCustomerId, "Transfer", receiverMsg);

            return new CardResult(true, $"Successfully transferred \u20B9{amount:N2} using card ending in {last4} to account {destAccNum}!", CardId: null, TransactionNumber: transNo);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Transfer failed: " + ex.Message);
        }
    }

    public async Task<CardResult> ApplyForCreditFacilityAsync(int customerId, decimal requestedLimit, string employment, decimal income, string incomeSource, string purpose)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Verify customer exists and is active & KYC-Verified
        var custCmd = new SqlCommand("SELECT IsActive, KYCStatus FROM Customers WHERE CustomerId = @CustomerId", conn);
        custCmd.Parameters.AddWithValue("@CustomerId", customerId);
        string? kycStatus = null;
        bool isActive = false;
        using (var reader = await custCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                isActive = reader.GetBoolean(0);
                kycStatus = reader.GetString(1);
            }
        }

        if (!isActive) return new CardResult(false, "Customer account is inactive.");
        if (kycStatus != "Verified") return new CardResult(false, "Credit facility applications require verified KYC status.");

        // 2. Check if there is already an active or pending credit facility application
        var checkCmd = new SqlCommand("SELECT Status FROM CreditFacilities WHERE CustomerId = @CustomerId AND Status IN ('Pending', 'Active')", conn);
        checkCmd.Parameters.AddWithValue("@CustomerId", customerId);
        var existingStatus = await checkCmd.ExecuteScalarAsync() as string;

        if (existingStatus == "Pending") return new CardResult(false, "You already have a pending credit facility application under review.");
        if (existingStatus == "Active") return new CardResult(false, "You already have an active credit facility.");

        // 3. Insert the application
        var insertCmd = new SqlCommand(
            "INSERT INTO CreditFacilities (CustomerId, TotalLimit, AvailableLimit, Status, Employment, Income, SourceOfIncome, Purpose) " +
            "VALUES (@CustomerId, @RequestedLimit, 0, 'Pending', @Employment, @Income, @SourceOfIncome, @Purpose)", conn);
        insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
        insertCmd.Parameters.AddWithValue("@RequestedLimit", requestedLimit);
        insertCmd.Parameters.AddWithValue("@Employment", employment);
        insertCmd.Parameters.AddWithValue("@Income", income);
        insertCmd.Parameters.AddWithValue("@SourceOfIncome", incomeSource);
        insertCmd.Parameters.AddWithValue("@Purpose", purpose);
        await insertCmd.ExecuteNonQueryAsync();

        return new CardResult(true, "Credit facility application submitted successfully.");
    }

    public async Task<object?> GetCreditFacilityAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Check if there is an active facility with an outstanding balance
        var checkCmd = new SqlCommand(
            "SELECT FacilityId, OutstandingBalance, TotalLimit FROM CreditFacilities WHERE CustomerId = @CustomerId AND Status = 'Active'", conn);
        checkCmd.Parameters.AddWithValue("@CustomerId", customerId);
        int facilityId = 0;
        decimal outstanding = 0;
        decimal totalLimit = 0;
        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                facilityId = reader.GetInt32(0);
                outstanding = reader.GetDecimal(1);
                totalLimit = reader.GetDecimal(2);
            }
        }

        // If active facility has outstanding balance, auto-check if we need to apply a penalty
        if (facilityId > 0 && outstanding > 0)
        {
            // Check if a penalty was already applied in the last 30 days
            var penaltyCheckCmd = new SqlCommand(
                "SELECT COUNT(1) FROM Transactions " +
                "WHERE TransactionType = 'Interest' " +
                "  AND Remarks LIKE '%Late Payment Penalty Applied%' " +
                "  AND Remarks LIKE '%Facility ID: ' + CAST(@FacilityId AS varchar) + '%' " +
                "  AND CreatedAt >= DATEADD(day, -30, SYSUTCDATETIME())", conn);
            penaltyCheckCmd.Parameters.AddWithValue("@FacilityId", facilityId);
            int appliedPenalties = (int)(await penaltyCheckCmd.ExecuteScalarAsync() ?? 0);

            if (appliedPenalties == 0)
            {
                // Auto-apply the penalty
                decimal penalty = Math.Max(25.00m, Math.Round(outstanding * 0.05m, 2));
                
                using var transaction = conn.BeginTransaction();
                try
                {
                    var updateCmd = new SqlCommand(
                        "UPDATE CreditFacilities SET OutstandingBalance = OutstandingBalance + @Penalty, AvailableLimit = AvailableLimit - @Penalty " +
                        "WHERE FacilityId = @FacilityId", conn, transaction);
                    updateCmd.Parameters.AddWithValue("@Penalty", penalty);
                    updateCmd.Parameters.AddWithValue("@FacilityId", facilityId);
                    await updateCmd.ExecuteNonQueryAsync();

                    var transNo = "TXN-CC-LATE-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                    var logCmd = new SqlCommand(
                        "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                        "VALUES (@TransNo, NULL, NULL, 'Interest', @Penalty, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
                    logCmd.Parameters.AddWithValue("@TransNo", transNo);
                    logCmd.Parameters.AddWithValue("@Penalty", penalty);
                    logCmd.Parameters.AddWithValue("@Remarks", $"Late Payment Penalty Applied (Facility ID: {facilityId})");
                    await logCmd.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    // Send notification
                    string notifMsg = $"A late payment penalty of \u20B9{penalty:N2} has been automatically added to your Credit Facility outstanding balance. New Outstanding: \u20B9{(outstanding + penalty):N2}.";
                    await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);
                }
                catch (Exception)
                {
                    transaction.Rollback();
                }
            }
        }

        var cmd = new SqlCommand(
            "SELECT FacilityId, TotalLimit, AvailableLimit, OutstandingBalance, Status, RejectionReason, Employment, Income, SourceOfIncome, Purpose " +
            "FROM CreditFacilities WHERE CustomerId = @CustomerId ORDER BY AppliedDate DESC", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        using var readerDetail = await cmd.ExecuteReaderAsync();
        if (await readerDetail.ReadAsync())
        {
            return new
            {
                FacilityId = readerDetail.GetInt32(0),
                TotalLimit = readerDetail.GetDecimal(1),
                AvailableLimit = readerDetail.GetDecimal(2),
                OutstandingBalance = readerDetail.GetDecimal(3),
                Status = readerDetail.GetString(4),
                RejectionReason = readerDetail.IsDBNull(5) ? null : readerDetail.GetString(5),
                Employment = readerDetail.IsDBNull(6) ? null : readerDetail.GetString(6),
                Income = readerDetail.IsDBNull(7) ? 0 : readerDetail.GetDecimal(7),
                SourceOfIncome = readerDetail.IsDBNull(8) ? null : readerDetail.GetString(8),
                Purpose = readerDetail.IsDBNull(9) ? null : readerDetail.GetString(9)
            };
        }
        return null;
    }

    public async Task<CardResult> ApplyForCreditCardAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Get active credit facility
        var facCmd = new SqlCommand("SELECT FacilityId, Status FROM CreditFacilities WHERE CustomerId = @CustomerId AND Status = 'Active'", conn);
        facCmd.Parameters.AddWithValue("@CustomerId", customerId);
        int facilityId = 0;
        using (var reader = await facCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                facilityId = reader.GetInt32(0);
            }
        }

        if (facilityId == 0) return new CardResult(false, "An active credit facility is required to apply for a credit card.");

        // 2. Check if a pending credit card application already exists
        var pendingCmd = new SqlCommand("SELECT COUNT(1) FROM CreditCardApplications WHERE CustomerId = @CustomerId AND Status = 'Pending'", conn);
        pendingCmd.Parameters.AddWithValue("@CustomerId", customerId);
        int pendingCount = (int)(await pendingCmd.ExecuteScalarAsync() ?? 0);
        if (pendingCount > 0) return new CardResult(false, "You already have a pending credit card application under review.");

        // 3. Check if customer already has 5 credit cards
        var cardCountCmd = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE FacilityId = @FacilityId AND Status = 'Active'", conn);
        cardCountCmd.Parameters.AddWithValue("@FacilityId", facilityId);
        int activeCardCount = (int)(await cardCountCmd.ExecuteScalarAsync() ?? 0);
        if (activeCardCount >= 5) return new CardResult(false, "Maximum number of credit cards (5) reached.");

        // 4. Insert the request
        var insertCmd = new SqlCommand(
            "INSERT INTO CreditCardApplications (CustomerId, FacilityId, Status) VALUES (@CustomerId, @FacilityId, 'Pending')", conn);
        insertCmd.Parameters.AddWithValue("@CustomerId", customerId);
        insertCmd.Parameters.AddWithValue("@FacilityId", facilityId);
        await insertCmd.ExecuteNonQueryAsync();

        return new CardResult(true, "Credit card application submitted successfully.");
    }

    public async Task<object?> GetPendingCreditCardApplicationAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT ApplicationId, Status, RejectionReason FROM CreditCardApplications WHERE CustomerId = @CustomerId ORDER BY AppliedDate DESC", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new
            {
                ApplicationId = reader.GetInt32(0),
                Status = reader.GetString(1),
                RejectionReason = reader.IsDBNull(2) ? null : reader.GetString(2)
            };
        }
        return null;
    }

    public async Task<List<object>> ListCustomerCardsAsync(int customerId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand(
            "SELECT c.CardId, c.CardNumberMasked, c.CardHolderName, c.ExpiryDate, c.DailyLimit, c.Status, c.CardType, " +
            "COALESCE(cf.TotalLimit, c.CreditLimit) AS CreditLimit, " +
            "COALESCE(cf.OutstandingBalance, c.OutstandingBalance) AS OutstandingBalance, " +
            "c.BlockedBy, c.FacilityId, c.AccountId " +
            "FROM Cards c " +
            "JOIN Accounts acc ON c.AccountId = acc.AccountId " +
            "LEFT JOIN CreditFacilities cf ON c.FacilityId = cf.FacilityId " +
            "WHERE acc.CustomerId = @CustomerId ORDER BY c.IssuedDate DESC", conn);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);

        var list = new List<object>();
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var expiry = reader.GetDateTime(3);
                var dbStatus = reader.GetString(5);
                var isExpired = expiry < DateTime.UtcNow.Date;
                var effectiveStatus = isExpired ? "Expired" : dbStatus;

                list.Add(new
                {
                    CardId = reader.GetInt32(0),
                    CardNumberMasked = reader.GetString(1),
                    CardHolderName = reader.GetString(2),
                    ExpiryDate = expiry,
                    DailyLimit = reader.IsDBNull(4) ? null : (decimal?)reader.GetDecimal(4),
                    Status = effectiveStatus,
                    CardType = reader.GetString(6),
                    CreditLimit = reader.IsDBNull(7) ? 0m : reader.GetDecimal(7),
                    OutstandingBalance = reader.GetDecimal(8),
                    BlockedBy = reader.IsDBNull(9) ? null : reader.GetString(9),
                    FacilityId = reader.IsDBNull(10) ? null : (int?)reader.GetInt32(10),
                    AccountId = reader.GetInt32(11)
                });
            }
        }
        return list;
    }

    public async Task<CardResult> IssueApprovedCreditCardAsync(int customerId, int facilityId, string cardHolderName, string pin)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Find customer's first active Checking/Savings account to satisfy NOT NULL AccountId constraint
        var accCmd = new SqlCommand(
            "SELECT TOP 1 AccountId FROM Accounts " +
            "WHERE CustomerId = @CustomerId AND Status = 'Active' AND AccountType IN ('Savings', 'Current')", conn);
        accCmd.Parameters.AddWithValue("@CustomerId", customerId);
        var accIdObj = await accCmd.ExecuteScalarAsync();
        if (accIdObj == null)
        {
            return new CardResult(false, "To issue a credit card, the customer must have at least one active savings or current account.");
        }
        int accountId = Convert.ToInt32(accIdObj);

        // Generate full card number (mock), starting with 5
        var rng = new Random();
        var rawCardNum = "5" + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999);
        var maskedCardNum = rawCardNum.Substring(0, 4) + "-xxxx-xxxx-" + rawCardNum.Substring(12, 4);

        // Expiry Date (5 years in the future)
        var expiryDate = DateTime.UtcNow.AddYears(5).Date;

        // Hash PIN
        var pinHash = PasswordHasher.HashPassword(pin);

        var cmd = new SqlCommand(
            "INSERT INTO Cards (AccountId, CardNumberMasked, CardHolderName, ExpiryDate, PinHash, DailyLimit, Status, IssuedDate, CardType, CreditLimit, OutstandingBalance, FacilityId) " +
            "VALUES (@AccountId, @CardNumberMasked, @CardHolderName, @ExpiryDate, @PinHash, 5000.00, 'Active', SYSUTCDATETIME(), 'Credit', 0, 0, @FacilityId); " +
            "SELECT CAST(scope_identity() AS int);", conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);
        cmd.Parameters.AddWithValue("@CardNumberMasked", maskedCardNum);
        cmd.Parameters.AddWithValue("@CardHolderName", cardHolderName);
        cmd.Parameters.AddWithValue("@ExpiryDate", expiryDate);
        cmd.Parameters.AddWithValue("@PinHash", pinHash);
        cmd.Parameters.AddWithValue("@FacilityId", facilityId);

        var cardId = (int)await cmd.ExecuteScalarAsync()!;

        // Send Notification
        string last4 = maskedCardNum.Length >= 4 ? maskedCardNum.Substring(maskedCardNum.Length - 4) : "";
        string notifMsg = $"Your new Credit card ending in {last4} has been approved and issued successfully.";
        await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);

        return new CardResult(true, $"Credit card issued successfully. Masked Card Number: {maskedCardNum}", cardId);
    }

    public async Task<string?> RevealCardNumberAsync(int cardId, string passwordConfirm, string userPasswordHash)
    {
        if (!PasswordHasher.VerifyPassword(passwordConfirm, userPasswordHash))
        {
            return null;
        }

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("SELECT CardNumberMasked FROM Cards WHERE CardId = @CardId", conn);
        cmd.Parameters.AddWithValue("@CardId", cardId);
        var masked = await cmd.ExecuteScalarAsync() as string;

        if (masked == null) return null;

        // Generate mock full number and CVV
        var rnd = new Random(cardId);
        var middle1 = rnd.Next(1000, 9999).ToString();
        var middle2 = rnd.Next(1000, 9999).ToString();
        var cvv = rnd.Next(100, 999).ToString();

        var fullNum = masked.Replace("XXXX-XXXX", middle1 + "-" + middle2).Replace("xxxx-xxxx", middle1 + "-" + middle2);
        return $"{fullNum}|CVV: {cvv}";
    }

    public async Task<CardResult> ApplyLatePenaltyAsync(int facilityId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Get credit facility details
        var cmd = new SqlCommand("SELECT CustomerId, OutstandingBalance, TotalLimit, AvailableLimit FROM CreditFacilities WHERE FacilityId = @FacilityId AND Status = 'Active'", conn);
        cmd.Parameters.AddWithValue("@FacilityId", facilityId);

        decimal outstanding = 0;
        decimal totalLimit = 0;
        decimal available = 0;
        int customerId = 0;

        using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                customerId = reader.GetInt32(0);
                outstanding = reader.GetDecimal(1);
                totalLimit = reader.GetDecimal(2);
                available = reader.GetDecimal(3);
            }
        }

        if (customerId == 0) return new CardResult(false, "Active Credit Facility not found.");
        if (outstanding <= 0) return new CardResult(false, "No outstanding balance on this credit facility. Penalty not applicable.");

        // Calculate late penalty: 5% of the outstanding balance, minimum \u20B925
        decimal penalty = Math.Max(25.00m, Math.Round(outstanding * 0.05m, 2));

        using var transaction = conn.BeginTransaction();
        try
        {
            // Increase outstanding balance, decrease available limit (can go negative)
            var updateCmd = new SqlCommand(
                "UPDATE CreditFacilities SET OutstandingBalance = OutstandingBalance + @Penalty, AvailableLimit = AvailableLimit - @Penalty " +
                "WHERE FacilityId = @FacilityId", conn, transaction);
            updateCmd.Parameters.AddWithValue("@Penalty", penalty);
            updateCmd.Parameters.AddWithValue("@FacilityId", facilityId);
            await updateCmd.ExecuteNonQueryAsync();

            // Insert transaction log
            var transNo = "TXN-CC-LATE-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, NULL, NULL, 'Interest', @Penalty, 'Success', @Remarks, SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@Penalty", penalty);
            logCmd.Parameters.AddWithValue("@Remarks", $"Late Payment Penalty Applied (Facility ID: {facilityId})");
            await logCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Send notification
            string notifMsg = $"A late payment penalty of \u20B9{penalty:N2} has been added to your Credit Facility outstanding balance. New Outstanding: \u20B9{(outstanding + penalty):N2}.";
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "Card", notifMsg);

            return new CardResult(true, $"Late payment penalty of \u20B9{penalty:N2} successfully applied to credit facility. New Outstanding: \u20B9{(outstanding + penalty):N2}.", CardId: null);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Failed to apply late payment penalty: " + ex.Message);
        }
    }
}
