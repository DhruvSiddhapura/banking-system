using System.Data;
using Microsoft.Data.SqlClient;
using asp.Helpers;
using asp.Services.Customer;

namespace asp.Services.Admin;

public class AdminService
{
    private readonly DbConnection _db;

    public AdminService(DbConnection db)
    {
        _db = db;
    }

    public async Task<object> GetStatisticsAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // 1. Total Customers
        var custCmd = new SqlCommand("SELECT COUNT(1) FROM Customers", conn);
        var totalCustomers = (int)(await custCmd.ExecuteScalarAsync() ?? 0);

        // 2. Total Accounts
        var accCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts", conn);
        var totalAccounts = (int)(await accCmd.ExecuteScalarAsync() ?? 0);

        // 3. Total Transactions
        var transCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions", conn);
        var totalTransactions = (int)(await transCmd.ExecuteScalarAsync() ?? 0);

        // 4. Total Loans
        var loanCmd = new SqlCommand("SELECT COUNT(1) FROM Loans", conn);
        var totalLoans = (int)(await loanCmd.ExecuteScalarAsync() ?? 0);

        // 5. Total FDs
        var fdCmd = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits", conn);
        var totalFDs = (int)(await fdCmd.ExecuteScalarAsync() ?? 0);

        // 6. Today's Transactions count and sum
        var todayCmd = new SqlCommand(
            "SELECT COUNT(1), COALESCE(SUM(Amount), 0) FROM Transactions " +
            "WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE) AND Status = 'Success'", conn);
        int todayCount = 0;
        decimal todaySum = 0;
        using (var reader = await todayCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                todayCount = reader.GetInt32(0);
                todaySum = reader.GetDecimal(1);
            }
        }

        return new
        {
            TotalCustomers = totalCustomers,
            TotalAccounts = totalAccounts,
            TotalTransactions = totalTransactions,
            TotalLoans = totalLoans,
            TotalFDs = totalFDs,
            TodaysTransactionsCount = todayCount,
            TodaysTransactionsVolume = todaySum
        };
    }

    public async Task<List<object>> GetDashboardSummaryAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Retrieve latest 5 pending loans, latest 5 pending customers, and latest 5 transactions
        var cmd = new SqlCommand(
            "SELECT TOP 5 t.TransactionNumber, t.TransactionType, t.Amount, t.Status, t.CreatedAt, " +
            "COALESCE(c.FirstName + ' ' + c.LastName, 'System') AS InitiatedBy " +
            "FROM Transactions t " +
            "LEFT JOIN Accounts a ON t.FromAccountId = a.AccountId " +
            "LEFT JOIN Customers c ON a.CustomerId = c.CustomerId " +
            "ORDER BY t.CreatedAt DESC", conn);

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
                    CreatedAt = reader.GetDateTime(4),
                    InitiatedBy = reader.GetString(5)
                });
            }
        }
        return list;
    }

    public async Task<object> GetAdminDashboardDataAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        // Section 2: Today's Overview
        var cmdCustTotal = new SqlCommand("SELECT COUNT(1) FROM Customers", conn);
        int totalCustomers = (int)(await cmdCustTotal.ExecuteScalarAsync() ?? 0);

        var cmdCustToday = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayCustomers = (int)(await cmdCustToday.ExecuteScalarAsync() ?? 0);

        var cmdAccTotal = new SqlCommand("SELECT COUNT(1) FROM Accounts", conn);
        int totalAccounts = (int)(await cmdAccTotal.ExecuteScalarAsync() ?? 0);

        var cmdAccToday = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE CAST(OpenedDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayAccounts = (int)(await cmdAccToday.ExecuteScalarAsync() ?? 0);

        var cmdCardTotal = new SqlCommand("SELECT COUNT(1) FROM Cards", conn);
        int totalCards = (int)(await cmdCardTotal.ExecuteScalarAsync() ?? 0);

        var cmdCardToday = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE CAST(IssuedDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayCards = (int)(await cmdCardToday.ExecuteScalarAsync() ?? 0);

        var cmdLoanTotal = new SqlCommand("SELECT COUNT(1) FROM Loans", conn);
        int totalLoans = (int)(await cmdLoanTotal.ExecuteScalarAsync() ?? 0);

        var cmdLoanToday = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE CAST(AppliedDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayLoans = (int)(await cmdLoanToday.ExecuteScalarAsync() ?? 0);

        var cmdFdTotal = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits", conn);
        int totalFDs = (int)(await cmdFdTotal.ExecuteScalarAsync() ?? 0);

        var cmdFdToday = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int todayFDs = (int)(await cmdFdToday.ExecuteScalarAsync() ?? 0);

        var cmdTxCount = new SqlCommand("SELECT COUNT(1) FROM Transactions WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE) AND Status = 'Success'", conn);
        int todayTxCount = (int)(await cmdTxCount.ExecuteScalarAsync() ?? 0);

        var cmdTxVolume = new SqlCommand("SELECT COALESCE(SUM(Amount), 0) FROM Transactions WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE) AND Status = 'Success'", conn);
        decimal todayTxVolume = Convert.ToDecimal(await cmdTxVolume.ExecuteScalarAsync() ?? 0.00m);

        // Section 3: Pending Action Center
        var cmdKyc = new SqlCommand("SELECT COUNT(1) FROM AccountOpeningApplications WHERE OverallStatus = 'UnderReview'", conn);
        int pendingKyc = (int)(await cmdKyc.ExecuteScalarAsync() ?? 0);

        var cmdPendingLoans = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE Status = 'Applied'", conn);
        int pendingLoans = (int)(await cmdPendingLoans.ExecuteScalarAsync() ?? 0);

        var cmdPendingCards = new SqlCommand(
            "SELECT " +
            "(SELECT COUNT(1) FROM Cards c WHERE c.Status = 'Active' AND c.CardType = 'Debit' AND CAST(c.IssuedDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) " +
            "AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('ApproveCard', 'RejectCard', 'UnblockCard', 'ReplaceCard') AND al.EntityId = CAST(c.CardId AS VARCHAR(50)))) + " +
            "(SELECT COUNT(1) FROM CreditFacilities WHERE Status = 'Pending') + " +
            "(SELECT COUNT(1) FROM CreditCardApplications WHERE Status = 'Pending')", conn);
        int pendingCards = (int)(await cmdPendingCards.ExecuteScalarAsync() ?? 0);

        var cmdCardReplacements = new SqlCommand(
            "SELECT COUNT(1) FROM Cards c WHERE c.Status = 'Replaced' " +
            "AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('ReplaceCard', 'RejectReplacement') AND al.EntityId = CAST(c.CardId AS VARCHAR(50)))", conn);
        int pendingReplacements = (int)(await cmdCardReplacements.ExecuteScalarAsync() ?? 0);

        var cmdCardUnblocks = new SqlCommand(
            "SELECT COUNT(1) FROM Cards c WHERE c.Status = 'Blocked' AND (c.BlockedBy IS NULL OR c.BlockedBy = 'User' OR c.BlockedBy = 'AdminRequest') " +
            "AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('UnblockCard', 'RejectUnblock') AND al.EntityId = CAST(c.CardId AS VARCHAR(50)))", conn);
        int pendingUnblocks = (int)(await cmdCardUnblocks.ExecuteScalarAsync() ?? 0);

        var cmdAccountUnfreezes = new SqlCommand(
            "SELECT COUNT(1) FROM Accounts a WHERE a.Status = 'Frozen' " +
            "AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Account' AND al.Action IN ('UnfreezeAccount', 'RejectUnfreeze') AND al.EntityId = CAST(a.AccountId AS VARCHAR(50)))", conn);
        int pendingUnfreezes = (int)(await cmdAccountUnfreezes.ExecuteScalarAsync() ?? 0);

        var cmdAccountClosures = new SqlCommand(
            "SELECT COUNT(1) FROM Accounts a WHERE a.Status = 'Closed' " +
            "AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Account' AND al.Action IN ('CloseAccount', 'RejectClosure') AND al.EntityId = CAST(a.AccountId AS VARCHAR(50)))", conn);
        int pendingClosures = (int)(await cmdAccountClosures.ExecuteScalarAsync() ?? 0);

        // Section 4: Business Summary
        var cmdDep = new SqlCommand("SELECT COALESCE(SUM(Balance), 0) FROM Accounts WHERE Status = 'Active'", conn);
        decimal totalDeposits = Convert.ToDecimal(await cmdDep.ExecuteScalarAsync() ?? 0.00m);

        var cmdLoanPortfolio = new SqlCommand("SELECT COALESCE(SUM(RemainingBalance), 0) FROM Loans WHERE Status = 'Active'", conn);
        decimal totalLoanPortfolio = Convert.ToDecimal(await cmdLoanPortfolio.ExecuteScalarAsync() ?? 0.00m);

        var cmdFdPrincipal = new SqlCommand("SELECT COALESCE(SUM(PrincipalAmount), 0) FROM FixedDeposits WHERE Status = 'Active'", conn);
        decimal totalFixedDeposits = Convert.ToDecimal(await cmdFdPrincipal.ExecuteScalarAsync() ?? 0.00m);

        var cmdActiveCards = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE Status = 'Active'", conn);
        int totalActiveCards = (int)(await cmdActiveCards.ExecuteScalarAsync() ?? 0);

        var cmdActiveAccounts = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE Status = 'Active'", conn);
        int totalActiveAccounts = (int)(await cmdActiveAccounts.ExecuteScalarAsync() ?? 0);

        // Section 5: Recent Critical Activity
        var cmdCritical = new SqlCommand(
            "SELECT TOP 10 al.Timestamp, COALESCE(u.Username, 'System') AS Actor, al.Module, al.Action, al.Status " +
            "FROM AuditLogs al " +
            "LEFT JOIN Users u ON al.UserId = u.UserId " +
            "ORDER BY al.Timestamp DESC", conn);
        
        var criticalActivities = new List<object>();
        using (var reader = await cmdCritical.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                criticalActivities.Add(new
                {
                    Timestamp = reader.GetDateTime(0),
                    Actor = reader.GetString(1),
                    Module = reader.GetString(2),
                    Action = reader.GetString(3),
                    Status = reader.GetString(4)
                });
            }
        }

        // Section 6: System Status
        var cmdLocked = new SqlCommand("SELECT COUNT(1) FROM Users WHERE IsLocked = 1", conn);
        int lockedUsers = (int)(await cmdLocked.ExecuteScalarAsync() ?? 0);

        var cmdFrozen = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE Status = 'Frozen'", conn);
        int frozenAccounts = (int)(await cmdFrozen.ExecuteScalarAsync() ?? 0);

        var cmdInactive = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE IsActive = 0", conn);
        int inactiveCustomers = (int)(await cmdInactive.ExecuteScalarAsync() ?? 0);

        var cmdFailedLogins = new SqlCommand(
            "SELECT COUNT(1) FROM AuditLogs WHERE Action = 'Login' AND Status = 'Failure' " +
            "AND CAST(Timestamp AS DATE) = CAST(SYSUTCDATETIME() AS DATE)", conn);
        int failedLoginsToday = (int)(await cmdFailedLogins.ExecuteScalarAsync() ?? 0);

        var cmdUnreadNotifs = new SqlCommand("SELECT COUNT(1) FROM Notifications WHERE IsRead = 0", conn);
        int systemNotifications = (int)(await cmdUnreadNotifs.ExecuteScalarAsync() ?? 0);

        return new
        {
            Overview = new
            {
                TotalCustomers = totalCustomers,
                TodayCustomersChange = todayCustomers,
                TotalAccounts = totalAccounts,
                TodayAccountsChange = todayAccounts,
                TotalCards = totalCards,
                TodayCardsChange = todayCards,
                TotalLoans = totalLoans,
                TodayLoansChange = todayLoans,
                TotalFDs = totalFDs,
                TodayFDsChange = todayFDs,
                TodaysTransactionsCount = todayTxCount,
                TodaysTransactionsVolume = todayTxVolume
            },
            PendingActions = new
            {
                PendingKYC = pendingKyc,
                PendingLoans = pendingLoans,
                PendingCardRequests = pendingCards,
                PendingCardReplacements = pendingReplacements,
                PendingCardUnblocks = pendingUnblocks,
                PendingAccountUnfreezes = pendingUnfreezes,
                PendingAccountClosures = pendingClosures
            },
            BusinessSummary = new
            {
                TotalDeposits = totalDeposits,
                TotalLoanPortfolio = totalLoanPortfolio,
                TotalFixedDeposits = totalFixedDeposits,
                TotalActiveCards = totalActiveCards,
            TotalActiveAccounts = totalActiveAccounts
            },
            CriticalActivity = criticalActivities,
            SystemStatus = new
            {
                LockedUsersCount = lockedUsers,
                FrozenAccountsCount = frozenAccounts,
                InactiveCustomersCount = inactiveCustomers,
                FailedLoginAttemptsToday = failedLoginsToday,
                SystemNotificationsCount = systemNotifications
            }
        };
    }

    public async Task<List<object>> GetPendingRequestsAsync()
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var list = new List<object>();

        // 1. KYC / Account Opening Application Requests
        var cmdKyc = new SqlCommand(
            "SELECT a.ApplicationId, a.ApplicationNumber, c.FirstName + ' ' + c.LastName, c.CustomerNumber, " +
            "a.RequestedAccountType, a.InitialDeposit, a.KycStatus, a.AccountStatus, a.OverallStatus, a.SubmittedAt, " +
            "c.DOB, c.Email, c.Phone, c.CustomerType, " +
            "c.PanNumber, c.AadhaarNumber, c.DrivingLicenceNumber, c.PassportNumber " +
            "FROM AccountOpeningApplications a " +
            "JOIN Customers c ON a.CustomerId = c.CustomerId " +
            "WHERE a.OverallStatus = 'UnderReview'", conn);
        using (var reader = await cmdKyc.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                var appNum = reader.GetString(1);
                var fullName = reader.GetString(2);
                var custNo = reader.GetString(3);
                var accType = reader.GetString(4);
                var deposit = reader.GetDecimal(5);
                var kycStatus = reader.GetString(6);
                var accStatus = reader.GetString(7);
                var overallStatus = reader.GetString(8);
                var submitted = reader.GetDateTime(9);
                var dob = reader.GetDateTime(10);
                var email = reader.GetString(11);
                var phone = reader.GetString(12);
                var custType = reader.GetString(13);
                var pan = reader.IsDBNull(14) ? "N/A" : reader.GetString(14);
                var aadhaar = reader.IsDBNull(15) ? "N/A" : reader.GetString(15);
                var dl = reader.IsDBNull(16) ? "N/A" : reader.GetString(16);
                var passport = reader.IsDBNull(17) ? "N/A" : reader.GetString(17);

                list.Add(new
                {
                    RequestId = $"KYC_{id}",
                    RequestType = "KYC",
                    CustomerName = fullName,
                    CustomerNumber = custNo,
                    Amount = deposit,
                    SummaryText = $"Account Opening - {accType} (\u20B9{deposit:N2})",
                    SubmittedDate = submitted,
                    Priority = submitted < DateTime.UtcNow.AddDays(-2) ? "High" : "Normal",
                    Details = new
                    {
                        ApplicationId = id,
                        ApplicationNumber = appNum,
                        FullName = fullName,
                        CustomerNumber = custNo,
                        RequestedAccountType = accType,
                        InitialDeposit = deposit,
                        KycStatus = kycStatus,
                        AccountStatus = accStatus,
                        OverallStatus = overallStatus,
                        SubmittedDate = submitted,
                        DOB = dob.ToString("yyyy-MM-dd"),
                        Email = email,
                        Phone = phone,
                        CustomerType = custType,
                        PanNumber = pan,
                        AadhaarNumber = aadhaar,
                        DrivingLicenceNumber = dl,
                        PassportNumber = passport
                    }
                });
            }
        }

        // 2. Loan Requests
        var cmdLoans = new SqlCommand(
            "SELECT l.LoanId, c.CustomerNumber, c.FirstName + ' ' + c.LastName, l.LoanAmount, l.InterestRate, l.TenureMonths, l.Status, l.AppliedDate, b.BranchName " +
            "FROM Loans l JOIN Customers c ON l.CustomerId = c.CustomerId JOIN Branches b ON l.BranchId = b.BranchId WHERE l.Status = 'Applied'", conn);
        using (var reader = await cmdLoans.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                var amount = reader.GetDecimal(3);
                list.Add(new
                {
                    RequestId = $"LOAN_{id}",
                    RequestType = "Loan",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = amount,
                    SummaryText = $"Loan Request - \u20B9{amount:N2} (Tenure: {reader.GetInt32(5)} Months)",
                    SubmittedDate = reader.GetDateTime(7),
                    Priority = amount > 10000m || reader.GetDateTime(7) < DateTime.UtcNow.AddDays(-2) ? "High" : "Normal",
                    Details = new
                    {
                        LoanId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        LoanAmount = amount,
                        InterestRate = reader.GetDecimal(4),
                        TenureMonths = reader.GetInt32(5),
                        Status = reader.GetString(6),
                        AppliedDate = reader.GetDateTime(7),
                        BranchName = reader.GetString(8)
                    }
                });
            }
        }

        // 3. Card Requests (Active debit cards issued today that have not been approved/rejected yet)
        var cmdCards = new SqlCommand(
            "SELECT card.CardId, cust.CustomerNumber, cust.FirstName + ' ' + cust.LastName, card.CardNumberMasked, card.CardHolderName, card.ExpiryDate, card.DailyLimit, card.Status, card.IssuedDate, acc.AccountNumber " +
            "FROM Cards card JOIN Accounts acc ON card.AccountId = acc.AccountId JOIN Customers cust ON acc.CustomerId = cust.CustomerId " +
            "WHERE card.Status = 'Active' AND card.CardType = 'Debit' AND CAST(card.IssuedDate AS DATE) = CAST(SYSUTCDATETIME() AS DATE) " +
            "  AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('ApproveCard', 'RejectCard', 'UnblockCard', 'ReplaceCard') AND al.EntityId = CAST(card.CardId AS VARCHAR(50)))", conn);
        using (var reader = await cmdCards.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                list.Add(new
                {
                    RequestId = $"CARD_{id}",
                    RequestType = "Card",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = (decimal?)null,
                    SummaryText = $"New Card Request ({reader.GetString(3)})",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = "Normal",
                    Details = new
                    {
                        CardId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        CardNumberMasked = reader.GetString(3),
                        CardHolderName = reader.GetString(4),
                        ExpiryDate = reader.GetDateTime(5).ToString("MM/yy"),
                        DailyLimit = reader.IsDBNull(6) ? 5000.00m : reader.GetDecimal(6),
                        Status = reader.GetString(7),
                        IssuedDate = reader.GetDateTime(8),
                        AccountNumber = reader.GetString(9)
                    }
                });
            }
        }

        // 4. Card Replacement Requests
        var cmdCardReplacements = new SqlCommand(
            "SELECT card.CardId, " +
            "COALESCE(cust.CustomerNumber, cust2.CustomerNumber, 'N/A') AS CustomerNumber, " +
            "COALESCE(cust.FirstName + ' ' + cust.LastName, cust2.FirstName + ' ' + cust2.LastName, 'Customer') AS FullName, " +
            "card.CardNumberMasked, card.CardHolderName, card.ExpiryDate, card.DailyLimit, card.Status, card.IssuedDate, " +
            "COALESCE(acc.AccountNumber, 'CREDIT-FACILITY') AS AccountNumber " +
            "FROM Cards card " +
            "LEFT JOIN Accounts acc ON card.AccountId = acc.AccountId " +
            "LEFT JOIN Customers cust ON acc.CustomerId = cust.CustomerId " +
            "LEFT JOIN CreditFacilities cf ON card.FacilityId = cf.FacilityId " +
            "LEFT JOIN Customers cust2 ON cf.CustomerId = cust2.CustomerId " +
            "WHERE card.Status = 'Replaced' " +
            "  AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('ReplaceCard', 'RejectReplacement') AND al.EntityId = CAST(card.CardId AS VARCHAR(50)))", conn);
        using (var reader = await cmdCardReplacements.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                list.Add(new
                {
                    RequestId = $"REPLACE_{id}",
                    RequestType = "Card Replacement",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = (decimal?)null,
                    SummaryText = $"Card Replacement for {reader.GetString(3)}",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = "Normal",
                    Details = new
                    {
                        CardId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        CardNumberMasked = reader.GetString(3),
                        CardHolderName = reader.GetString(4),
                        ExpiryDate = reader.GetDateTime(5).ToString("MM/yy"),
                        DailyLimit = reader.IsDBNull(6) ? 5000.00m : reader.GetDecimal(6),
                        Status = reader.GetString(7),
                        IssuedDate = reader.GetDateTime(8),
                        AccountNumber = reader.GetString(9),
                        ReplacementReason = "Lost / Damaged / Defective card"
                    }
                });
            }
        }

        var cmdCardUnblocks = new SqlCommand(
            "SELECT card.CardId, " +
            "COALESCE(cust.CustomerNumber, cust2.CustomerNumber, 'N/A') AS CustomerNumber, " +
            "COALESCE(cust.FirstName + ' ' + cust.LastName, cust2.FirstName + ' ' + cust2.LastName, 'Customer') AS FullName, " +
            "card.CardNumberMasked, card.CardHolderName, card.ExpiryDate, card.DailyLimit, card.Status, card.IssuedDate, " +
            "COALESCE(acc.AccountNumber, 'CREDIT-FACILITY') AS AccountNumber " +
            "FROM Cards card " +
            "LEFT JOIN Accounts acc ON card.AccountId = acc.AccountId " +
            "LEFT JOIN Customers cust ON acc.CustomerId = cust.CustomerId " +
            "LEFT JOIN CreditFacilities cf ON card.FacilityId = cf.FacilityId " +
            "LEFT JOIN Customers cust2 ON cf.CustomerId = cust2.CustomerId " +
            "WHERE card.Status = 'Blocked' AND (card.BlockedBy IS NULL OR card.BlockedBy = 'User' OR card.BlockedBy = 'AdminRequest') " +
            "  AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Cards' AND al.Action IN ('UnblockCard', 'RejectUnblock') AND al.EntityId = CAST(card.CardId AS VARCHAR(50)))", conn);
        using (var reader = await cmdCardUnblocks.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                list.Add(new
                {
                    RequestId = $"UNBLOCK_{id}",
                    RequestType = "Card Unblock",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = (decimal?)null,
                    SummaryText = $"Card Unblock - {reader.GetString(3)}",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = "Normal",
                    Details = new
                    {
                        CardId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        CardNumberMasked = reader.GetString(3),
                        CardHolderName = reader.GetString(4),
                        ExpiryDate = reader.GetDateTime(5).ToString("MM/yy"),
                        DailyLimit = reader.IsDBNull(6) ? 5000.00m : reader.GetDecimal(6),
                        Status = reader.GetString(7),
                        IssuedDate = reader.GetDateTime(8),
                        AccountNumber = reader.GetString(9),
                        BlockedReason = "Temporary block requested by customer"
                    }
                });
            }
        }

        // 6. Account Unfreeze Requests
        var cmdUnfreezes = new SqlCommand(
            "SELECT acc.AccountId, cust.CustomerNumber, cust.FirstName + ' ' + cust.LastName, acc.AccountNumber, acc.Balance, acc.Status, acc.AccountType, acc.MinimumBalance, acc.OpenedDate " +
            "FROM Accounts acc JOIN Customers cust ON acc.CustomerId = cust.CustomerId " +
            "WHERE acc.Status = 'Frozen' " +
            "  AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Account' AND al.Action IN ('UnfreezeAccount', 'RejectUnfreeze') AND al.EntityId = CAST(acc.AccountId AS VARCHAR(50)))", conn);
        using (var reader = await cmdUnfreezes.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                var balance = reader.GetDecimal(4);
                list.Add(new
                {
                    RequestId = $"UNFREEZE_{id}",
                    RequestType = "Account Unfreeze",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = balance,
                    SummaryText = $"Account Unfreeze - #{reader.GetString(3)} (Balance: \u20B9{balance:N2})",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = balance > 10000m ? "High" : "Normal",
                    Details = new
                    {
                        AccountId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        AccountNumber = reader.GetString(3),
                        Balance = balance,
                        Status = reader.GetString(5),
                        AccountType = reader.GetString(6),
                        MinimumBalance = reader.GetDecimal(7),
                        OpenedDate = reader.GetDateTime(8)
                    }
                });
            }
        }

        // 7. Account Closure Requests
        var cmdClosures = new SqlCommand(
            "SELECT acc.AccountId, cust.CustomerNumber, cust.FirstName + ' ' + cust.LastName, acc.AccountNumber, acc.Balance, acc.Status, acc.AccountType, acc.MinimumBalance, acc.OpenedDate " +
            "FROM Accounts acc JOIN Customers cust ON acc.CustomerId = cust.CustomerId " +
            "WHERE acc.Status = 'Closed' " +
            "  AND NOT EXISTS (SELECT 1 FROM AuditLogs al WHERE al.Module = 'Account' AND al.Action IN ('CloseAccount', 'RejectClosure') AND al.EntityId = CAST(acc.AccountId AS VARCHAR(50)))", conn);
        using (var reader = await cmdClosures.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                var balance = reader.GetDecimal(4);
                list.Add(new
                {
                    RequestId = $"CLOSE_{id}",
                    RequestType = "Account Closure",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = balance,
                    SummaryText = $"Account Closure - #{reader.GetString(3)} (Balance: \u20B9{balance:N2})",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = balance > 0m ? "High" : "Normal",
                    Details = new
                    {
                        AccountId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        AccountNumber = reader.GetString(3),
                        Balance = balance,
                        Status = reader.GetString(5),
                        AccountType = reader.GetString(6),
                        MinimumBalance = reader.GetDecimal(7),
                        OpenedDate = reader.GetDateTime(8),
                        ClosureReason = "Customer request to terminate account portfolio"
                    }
                });
            }
        }

        // 8. Credit Facility Applications
        var cmdFacilities = new SqlCommand(
            "SELECT cf.FacilityId, cust.CustomerNumber, cust.FirstName + ' ' + cust.LastName, cf.TotalLimit, cf.Employment, cf.Income, cf.SourceOfIncome, cf.Purpose, cf.AppliedDate " +
            "FROM CreditFacilities cf JOIN Customers cust ON cf.CustomerId = cust.CustomerId " +
            "WHERE cf.Status = 'Pending'", conn);
        using (var reader = await cmdFacilities.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                var limit = reader.GetDecimal(3);
                list.Add(new
                {
                    RequestId = $"FACILITY_{id}",
                    RequestType = "Credit Facility",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = limit,
                    SummaryText = $"Credit Facility Application - \u20B9{limit:N2}",
                    SubmittedDate = reader.GetDateTime(8),
                    Priority = limit >= 50000m ? "High" : "Normal",
                    Details = new
                    {
                        FacilityId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        RequestedLimit = limit,
                        Employment = reader.IsDBNull(4) ? "N/A" : reader.GetString(4),
                        Income = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
                        SourceOfIncome = reader.IsDBNull(6) ? "N/A" : reader.GetString(6),
                        Purpose = reader.IsDBNull(7) ? "N/A" : reader.GetString(7),
                        AppliedDate = reader.GetDateTime(8)
                    }
                });
            }
        }

        // 9. Credit Card Requests
        var cmdCreditCards = new SqlCommand(
            "SELECT cc.ApplicationId, cust.CustomerNumber, cust.FirstName + ' ' + cust.LastName, cc.AppliedDate, cc.CustomerId, cc.FacilityId " +
            "FROM CreditCardApplications cc JOIN Customers cust ON cc.CustomerId = cust.CustomerId " +
            "WHERE cc.Status = 'Pending'", conn);
        using (var reader = await cmdCreditCards.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                list.Add(new
                {
                    RequestId = $"CCAPP_{id}",
                    RequestType = "Credit Card",
                    CustomerName = reader.GetString(2),
                    CustomerNumber = reader.GetString(1),
                    Amount = (decimal?)null,
                    SummaryText = "Credit Card Request",
                    SubmittedDate = reader.GetDateTime(3),
                    Priority = "Normal",
                    Details = new
                    {
                        ApplicationId = id,
                        CustomerNumber = reader.GetString(1),
                        FullName = reader.GetString(2),
                        AppliedDate = reader.GetDateTime(3),
                        CustomerId = reader.GetInt32(4),
                        FacilityId = reader.GetInt32(5)
                    }
                });
            }
        }

        return list.OrderByDescending(x => {
            var prop = x.GetType().GetProperty("Priority");
            return prop != null ? prop.GetValue(x, null) as string : "Normal";
        }).ThenByDescending(x => {
            var prop = x.GetType().GetProperty("SubmittedDate");
            return prop != null ? (DateTime)prop.GetValue(x, null) : DateTime.MinValue;
        }).Cast<object>().ToList();
    }

    public async Task<CardResult> ApproveRequestAsync(string requestId)
    {
        var parts = requestId.Split('_');
        if (parts.Length < 2) return new CardResult(false, "Invalid Request ID format.");

        string type = parts[0].ToUpper();
        int id = Convert.ToInt32(parts[1]);

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        if (type == "KYC")
        {
            var kycRes = await ApproveKycAsync(id);
            if (!kycRes.Success && kycRes.Message != "KYC has already been approved.") return kycRes;
            return await ApproveAccountAsync(id);
        }
        else if (type == "LOAN")
        {
            var result = await ServiceManager.Loan.ApproveLoanAsync(id);
            if (result.Success)
            {
                var auditCmd = new SqlCommand(
                    "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                    "VALUES ('Loan', 'ApproveLoan', 'Loans', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
                auditCmd.Parameters.AddWithValue("@Id", id.ToString());
                auditCmd.Parameters.AddWithValue("@Details", $"Loan #{id} application approved by administrator.");
                await auditCmd.ExecuteNonQueryAsync();
            }
            return new CardResult(result.Success, result.Message);
        }
        else if (type == "CARD")
        {
            var cmd = new SqlCommand("UPDATE Cards SET Status = 'Active' WHERE CardId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'ApproveCard', 'Cards', @Id, 'Success', 'Card request approved by admin.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCardAsync(id, "Card", "Your request for a new virtual card has been approved by the administrator.");
            return new CardResult(true, "Card provision request approved.");
        }
        else if (type == "REPLACE")
        {
            var checkCmd = new SqlCommand("SELECT CardId, AccountId, CardHolderName, PinHash, DailyLimit, CardType, CreditLimit, FacilityId FROM Cards WHERE CardId = @Id", conn);
            checkCmd.Parameters.AddWithValue("@Id", id);
            int cardFoundId = 0;
            int? accId = null;
            string holder = "Card Holder";
            string pin = "";
            decimal? limit = null;
            string cardType = "Debit";
            decimal creditLimit = 0;
            int? facilityId = null;

            using (var reader = await checkCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    cardFoundId = reader.GetInt32(0);
                    accId = reader.IsDBNull(1) ? null : (int?)reader.GetInt32(1);
                    holder = reader.GetString(2);
                    pin = reader.GetString(3);
                    limit = reader.IsDBNull(4) ? (decimal?)null : reader.GetDecimal(4);
                    cardType = reader.IsDBNull(5) ? "Debit" : reader.GetString(5);
                    creditLimit = reader.IsDBNull(6) ? 0m : reader.GetDecimal(6);
                    facilityId = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7);
                }
            }

            if (cardFoundId == 0) return new CardResult(false, "Old card details not found.");

            string normalizedCardType = (cardType != null && cardType.StartsWith("Credit", StringComparison.OrdinalIgnoreCase)) ? "Credit" : "Debit";

            var rng = new Random();
            string rawCardNum;
            if (normalizedCardType == "Credit")
            {
                rawCardNum = "5" + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999);
            }
            else
            {
                rawCardNum = "4" + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999) + rng.Next(1000, 9999);
            }
            var maskedCardNum = rawCardNum.Substring(0, 4) + "-xxxx-xxxx-" + rawCardNum.Substring(12, 4);

            var transaction = conn.BeginTransaction();
            try
            {
                var updateOld = new SqlCommand("UPDATE Cards SET Status = 'Replaced' WHERE CardId = @Id", conn, transaction);
                updateOld.Parameters.AddWithValue("@Id", id);
                await updateOld.ExecuteNonQueryAsync();

                var insertNew = new SqlCommand(
                    "INSERT INTO Cards (AccountId, CardNumberMasked, CardHolderName, ExpiryDate, PinHash, DailyLimit, Status, IssuedDate, CardType, CreditLimit, OutstandingBalance, FacilityId) " +
                    "VALUES (@AccountId, @CardNumberMasked, @CardHolderName, @Expiry, @Pin, @Limit, 'Active', SYSUTCDATETIME(), @CardType, @CreditLimit, 0, @FacilityId)", conn, transaction);
                insertNew.Parameters.AddWithValue("@AccountId", (object?)accId ?? DBNull.Value);
                insertNew.Parameters.AddWithValue("@CardNumberMasked", maskedCardNum);
                insertNew.Parameters.AddWithValue("@CardHolderName", holder);
                insertNew.Parameters.AddWithValue("@Expiry", DateTime.UtcNow.AddYears(5).Date);
                insertNew.Parameters.AddWithValue("@Pin", pin);
                insertNew.Parameters.AddWithValue("@Limit", (object?)limit ?? DBNull.Value);
                insertNew.Parameters.AddWithValue("@CardType", normalizedCardType);
                insertNew.Parameters.AddWithValue("@CreditLimit", creditLimit);
                insertNew.Parameters.AddWithValue("@FacilityId", (object?)facilityId ?? DBNull.Value);
                await insertNew.ExecuteNonQueryAsync();

                await transaction.CommitAsync();

                var auditCmd = new SqlCommand(
                    "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                    "VALUES ('Cards', 'ReplaceCard', 'Cards', @Id, 'Success', 'Replacement card issued.', SYSUTCDATETIME())", conn);
                auditCmd.Parameters.AddWithValue("@Id", id.ToString());
                await auditCmd.ExecuteNonQueryAsync();

                await ServiceManager.Notification.SendNotificationToCardAsync(id, "Card", "Your card replacement request has been approved. A new virtual card has been dispatched.");
                return new CardResult(true, "Card replacement completed and dispatched.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new CardResult(false, "Replacement transaction failed: " + ex.Message);
            }
        }
        else if (type == "UNBLOCK")
        {
            var cmd = new SqlCommand("UPDATE Cards SET Status = 'Active', BlockedBy = NULL WHERE CardId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'UnblockCard', 'Cards', @Id, 'Success', 'Card unblocked by admin.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCardAsync(id, "Card", "Your card unblock request has been approved. The card is now Active.");
            return new CardResult(true, "Card unblocked and activated.");
        }
        else if (type == "UNFREEZE")
        {
            var cmd = new SqlCommand("UPDATE Accounts SET Status = 'Active' WHERE AccountId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Account', 'UnfreezeAccount', 'Account', @Id, 'Success', 'Account unfreeze approved.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToAccountAsync(id, "Account", "Your account unfreeze request has been approved. The account is now Active.");
            return new CardResult(true, "Account unfreeze request approved.");
        }
        else if (type == "CLOSE")
        {
            var checkCmd = new SqlCommand("SELECT Balance FROM Accounts WHERE AccountId = @Id", conn);
            checkCmd.Parameters.AddWithValue("@Id", id);
            decimal balance = Convert.ToDecimal(await checkCmd.ExecuteScalarAsync() ?? 0.00m);

            if (balance != 0) return new CardResult(false, "Cannot close account while balance is non-zero.");

            var cmd = new SqlCommand("UPDATE Accounts SET Status = 'Closed', ClosedDate = SYSUTCDATETIME() WHERE AccountId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Account', 'CloseAccount', 'Account', @Id, 'Success', 'Account closed by admin.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToAccountAsync(id, "Account", "Your account closure request has been finalized and the account is now Closed.");
            return new CardResult(true, "Account closure successfully finalized.");
        }
        else if (type == "FACILITY")
        {
            var cmd = new SqlCommand(
                "UPDATE CreditFacilities SET Status = 'Active', AvailableLimit = TotalLimit, ApprovedDate = SYSUTCDATETIME() WHERE FacilityId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            // Get customer ID
            var custCmd = new SqlCommand("SELECT CustomerId, TotalLimit FROM CreditFacilities WHERE FacilityId = @Id", conn);
            custCmd.Parameters.AddWithValue("@Id", id);
            int custId = 0;
            decimal limit = 0;
            using (var reader = await custCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    custId = reader.GetInt32(0);
                    limit = reader.GetDecimal(1);
                }
            }

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'ApproveCreditFacility', 'CreditFacilities', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Credit Facility of \u20B9{limit:N2} approved by admin.");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCustomerAsync(custId, "Card", $"Your Credit Facility application for \u20B9{limit:N2} has been approved.");
            return new CardResult(true, "Credit Facility application approved.");
        }
        else if (type == "CCAPP")
        {
            // Get customer and facility info
            var ccCmd = new SqlCommand("SELECT CustomerId, FacilityId FROM CreditCardApplications WHERE ApplicationId = @Id", conn);
            ccCmd.Parameters.AddWithValue("@Id", id);
            int custId = 0;
            int facilityId = 0;
            using (var reader = await ccCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    custId = reader.GetInt32(0);
                    facilityId = reader.GetInt32(1);
                }
            }

            if (custId == 0) return new CardResult(false, "Application not found.");

            // Fetch Customer Name to auto-bind as CardHolderName
            string holderName = "Cardholder";
            var nameCmd = new SqlCommand("SELECT FirstName + ' ' + LastName FROM Customers WHERE CustomerId = @CustomerId", conn);
            nameCmd.Parameters.AddWithValue("@CustomerId", custId);
            var nameObj = await nameCmd.ExecuteScalarAsync();
            if (nameObj != null) holderName = nameObj.ToString();

            // Pin setup: auto-generate a 4-digit PIN
            var rnd = new Random();
            string genPin = rnd.Next(1000, 9999).ToString();

            // Call CardService to issue approved credit card FIRST
            var issueRes = await ServiceManager.Card.IssueApprovedCreditCardAsync(custId, facilityId, holderName, genPin);
            if (!issueRes.Success) return issueRes;

            // Update application status
            var cmd = new SqlCommand(
                "UPDATE CreditCardApplications SET Status = 'Approved', ApprovedDate = SYSUTCDATETIME() WHERE ApplicationId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'ApproveCreditCard', 'CreditCardApplications', @Id, 'Success', 'Credit Card request approved and card generated.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCustomerAsync(custId, "Card", $"Your Credit Card request has been approved. Initial PIN: {genPin}");

            return new CardResult(true, $"Credit card request approved successfully. Initial PIN: {genPin}");
        }

        return new CardResult(false, "Unknown request category type.");
    }

    public async Task<CardResult> RejectRequestAsync(string requestId, string reason)
    {
        var parts = requestId.Split('_');
        if (parts.Length < 2) return new CardResult(false, "Invalid Request ID format.");

        string type = parts[0].ToUpper();
        int id = Convert.ToInt32(parts[1]);

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        if (type == "KYC")
        {
            return await RejectKycAsync(id, reason);
        }
        else if (type == "LOAN")
        {
            var result = await ServiceManager.Loan.RejectLoanAsync(id, reason);
            if (result.Success)
            {
                var auditCmd = new SqlCommand(
                    "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                    "VALUES ('Loan', 'RejectLoan', 'Loans', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
                auditCmd.Parameters.AddWithValue("@Id", id.ToString());
                auditCmd.Parameters.AddWithValue("@Details", $"Loan #{id} application rejected by administrator: {reason}");
                await auditCmd.ExecuteNonQueryAsync();
            }
            return new CardResult(result.Success, result.Message);
        }
        else if (type == "CARD")
        {
            var accCmd = new SqlCommand("SELECT AccountId FROM Cards WHERE CardId = @Id", conn);
            accCmd.Parameters.AddWithValue("@Id", id);
            var accIdObj = await accCmd.ExecuteScalarAsync();
            int? accId = accIdObj != null ? Convert.ToInt32(accIdObj) : null;

            var cmd = new SqlCommand("UPDATE Cards SET Status = 'Blocked', BlockedBy = 'Admin' WHERE CardId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'RejectCard', 'Cards', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Card provision rejected by admin: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            if (accId.HasValue)
            {
                await ServiceManager.Notification.SendNotificationToAccountAsync(accId.Value, "Card", $"Your request for a new virtual card has been rejected by the administrator. Reason: {reason}");
            }
            return new CardResult(true, "Card provision request rejected.");
        }
        else if (type == "REPLACE")
        {
            var cmd = new SqlCommand("UPDATE Cards SET Status = 'Active' WHERE CardId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'RejectReplacement', 'Cards', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Card replacement rejected by admin: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCardAsync(id, "Card", $"Your card replacement request has been rejected. Reason: {reason}");
            return new CardResult(true, "Replacement request rejected; card remains active.");
        }
        else if (type == "UNBLOCK")
        {
            var cmd = new SqlCommand("UPDATE Cards SET BlockedBy = 'Admin' WHERE CardId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'RejectUnblock', 'Cards', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Card unblock rejected by admin: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCardAsync(id, "Card", $"Your card unblock request has been rejected. Reason: {reason}");
            return new CardResult(true, "Unblock request rejected; card remains blocked.");
        }
        else if (type == "UNFREEZE")
        {
            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Account', 'RejectUnfreeze', 'Account', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Account unfreeze rejected by admin: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToAccountAsync(id, "Account", $"Your account unfreeze request has been rejected. Reason: {reason}");
            return new CardResult(true, "Unfreeze request rejected; account remains frozen.");
        }
        else if (type == "CLOSE")
        {
            var cmd = new SqlCommand("UPDATE Accounts SET Status = 'Active', ClosedDate = NULL WHERE AccountId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Account', 'RejectClosure', 'Account', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Account closure rejected by admin: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToAccountAsync(id, "Account", $"Your account closure request has been rejected. Reason: {reason}");
            return new CardResult(true, "Closure request rejected; account restored to active.");
        }
        else if (type == "FACILITY")
        {
            var cmd = new SqlCommand("UPDATE CreditFacilities SET Status = 'Rejected', RejectionReason = @Reason WHERE FacilityId = @Id", conn);
            cmd.Parameters.AddWithValue("@Reason", reason);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            // Get customer ID
            var custCmd = new SqlCommand("SELECT CustomerId FROM CreditFacilities WHERE FacilityId = @Id", conn);
            custCmd.Parameters.AddWithValue("@Id", id);
            int custId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'RejectCreditFacility', 'CreditFacilities', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Credit Facility rejected: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCustomerAsync(custId, "Card", $"Your Credit Facility application has been rejected. Reason: {reason}");
            return new CardResult(true, "Credit Facility request rejected.");
        }
        else if (type == "CCAPP")
        {
            var cmd = new SqlCommand("UPDATE CreditCardApplications SET Status = 'Rejected', RejectionReason = @Reason WHERE ApplicationId = @Id", conn);
            cmd.Parameters.AddWithValue("@Reason", reason);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            // Get customer ID
            var custCmd = new SqlCommand("SELECT CustomerId FROM CreditCardApplications WHERE ApplicationId = @Id", conn);
            custCmd.Parameters.AddWithValue("@Id", id);
            int custId = Convert.ToInt32(await custCmd.ExecuteScalarAsync() ?? 0);

            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Cards', 'RejectCreditCard', 'CreditCardApplications', @Id, 'Success', @Details, SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", id.ToString());
            auditCmd.Parameters.AddWithValue("@Details", $"Credit Card request rejected: {reason}");
            await auditCmd.ExecuteNonQueryAsync();

            await ServiceManager.Notification.SendNotificationToCustomerAsync(custId, "Card", $"Your Credit Card request has been rejected. Reason: {reason}");
            return new CardResult(true, "Credit card request rejected.");
        }

        return new CardResult(false, "Unknown request category type.");
    }

    public async Task<object> GetEntitySummaryAsync(string entity)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        string key = entity.ToLower();
        if (key == "customer")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Customers", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE IsActive = 1", conn);
            var inactiveCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE IsActive = 0", conn);
            var kycVerCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE KYCStatus = 'Verified'", conn);
            var kycPenCmd = new SqlCommand("SELECT COUNT(1) FROM Customers WHERE KYCStatus = 'Pending'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                Inactive = (int)(await inactiveCmd.ExecuteScalarAsync() ?? 0),
                VerifiedKYC = (int)(await kycVerCmd.ExecuteScalarAsync() ?? 0),
                PendingKYC = (int)(await kycPenCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "account")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts", conn);
            var savingsCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE AccountType = 'Savings'", conn);
            var currentCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE AccountType = 'Current'", conn);
            var frozenCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE Status = 'Frozen'", conn);
            var closedCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE Status = 'Closed'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Savings = (int)(await savingsCmd.ExecuteScalarAsync() ?? 0),
                Current = (int)(await currentCmd.ExecuteScalarAsync() ?? 0),
                Frozen = (int)(await frozenCmd.ExecuteScalarAsync() ?? 0),
                Closed = (int)(await closedCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "card")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Cards", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE Status = 'Active'", conn);
            var blockedCmd = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE Status = 'Blocked'", conn);
            var expiredCmd = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE Status = 'Expired'", conn);
            var replacedCmd = new SqlCommand("SELECT COUNT(1) FROM Cards WHERE Status = 'Replaced'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                Blocked = (int)(await blockedCmd.ExecuteScalarAsync() ?? 0),
                Expired = (int)(await expiredCmd.ExecuteScalarAsync() ?? 0),
                Replaced = (int)(await replacedCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "loan")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Loans", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE Status = 'Active'", conn);
            var pendingCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE Status = 'Applied'", conn);
            var closedCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE Status = 'Closed'", conn);
            var rejectedCmd = new SqlCommand("SELECT COUNT(1) FROM Loans WHERE Status = 'Rejected'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                PendingApproval = (int)(await pendingCmd.ExecuteScalarAsync() ?? 0),
                Closed = (int)(await closedCmd.ExecuteScalarAsync() ?? 0),
                Rejected = (int)(await rejectedCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "fd")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits WHERE Status = 'Active'", conn);
            var maturedCmd = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits WHERE Status = 'Matured'", conn);
            var closedCmd = new SqlCommand("SELECT COUNT(1) FROM FixedDeposits WHERE Status = 'Closed'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                Matured = (int)(await maturedCmd.ExecuteScalarAsync() ?? 0),
                Closed = (int)(await closedCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "transaction")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions", conn);
            var todaySuccessCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions WHERE CAST(CreatedAt AS DATE) = CAST(SYSUTCDATETIME() AS DATE) AND Status = 'Success'", conn);
            var successCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions WHERE Status = 'Success'", conn);
            var failedCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions WHERE Status = 'Failed'", conn);
            var reversedCmd = new SqlCommand("SELECT COUNT(1) FROM Transactions WHERE Status = 'Reversed'", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                TodaySuccess = (int)(await todaySuccessCmd.ExecuteScalarAsync() ?? 0),
                Success = (int)(await successCmd.ExecuteScalarAsync() ?? 0),
                Failed = (int)(await failedCmd.ExecuteScalarAsync() ?? 0),
                Reversed = (int)(await reversedCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else if (key == "user")
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Users", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE IsActive = 1", conn);
            var lockedCmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE IsLocked = 1", conn);
            var inactiveCmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE IsActive = 0", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                Locked = (int)(await lockedCmd.ExecuteScalarAsync() ?? 0),
                Inactive = (int)(await inactiveCmd.ExecuteScalarAsync() ?? 0)
            };
        }
        else // beneficiary
        {
            var totalCmd = new SqlCommand("SELECT COUNT(1) FROM Beneficiaries", conn);
            var activeCmd = new SqlCommand("SELECT COUNT(1) FROM Beneficiaries WHERE IsActive = 1", conn);
            var inactiveCmd = new SqlCommand("SELECT COUNT(1) FROM Beneficiaries WHERE IsActive = 0", conn);

            return new
            {
                Total = (int)(await totalCmd.ExecuteScalarAsync() ?? 0),
                Active = (int)(await activeCmd.ExecuteScalarAsync() ?? 0),
                Inactive = (int)(await inactiveCmd.ExecuteScalarAsync() ?? 0)
            };
        }
    }

    public async Task<List<object>> ListAllAccountsAsync(string? status, string? type, string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT a.AccountId, a.AccountNumber, c.FirstName + ' ' + c.LastName AS OwnerName, 
                   a.AccountType, a.Balance, a.MinimumBalance, a.InterestRate, a.Status, a.OpenedDate, c.CustomerId 
            FROM Accounts a
            JOIN Customers c ON a.CustomerId = c.CustomerId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            query += " AND a.Status = @Status";
        }
        if (!string.IsNullOrEmpty(type) && type != "All")
        {
            query += " AND a.AccountType = @Type";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (a.AccountNumber LIKE @Search OR c.FirstName LIKE @Search OR c.LastName LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(type) && type != "All") cmd.Parameters.AddWithValue("@Type", type);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                AccountId = reader.GetInt32(0),
                AccountNumber = reader.GetString(1),
                OwnerName = reader.GetString(2),
                AccountType = reader.GetString(3),
                Balance = reader.GetDecimal(4),
                MinimumBalance = reader.GetDecimal(5),
                InterestRate = reader.IsDBNull(6) ? 0.00m : reader.GetDecimal(6),
                Status = reader.GetString(7),
                OpenedDate = reader.GetDateTime(8),
                CustomerId = reader.GetInt32(9)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllCardsAsync(string? status, string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT card.CardId, card.CardNumberMasked, card.CardHolderName, card.ExpiryDate, 
                   card.DailyLimit, card.Status, card.IssuedDate, acc.AccountNumber, acc.AccountId, cust.CustomerId 
            FROM Cards card
            JOIN Accounts acc ON card.AccountId = acc.AccountId
            JOIN Customers cust ON acc.CustomerId = cust.CustomerId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            query += " AND card.Status = @Status";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (card.CardNumberMasked LIKE @Search OR card.CardHolderName LIKE @Search OR acc.AccountNumber LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                CardId = reader.GetInt32(0),
                CardNumberMasked = reader.GetString(1),
                CardHolderName = reader.GetString(2),
                ExpiryDate = reader.GetDateTime(3),
                DailyLimit = reader.IsDBNull(4) ? 0.00m : reader.GetDecimal(4),
                Status = reader.GetString(5),
                IssuedDate = reader.GetDateTime(6),
                AccountNumber = reader.GetString(7),
                AccountId = reader.GetInt32(8),
                CustomerId = reader.GetInt32(9)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllLoansAsync(string? status, string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT l.LoanId, c.FirstName + ' ' + c.LastName AS BorrowerName, l.LoanAmount, 
                   l.InterestRate, l.TenureMonths, l.RemainingBalance, l.Status, l.AppliedDate, b.BranchName, c.CustomerId 
            FROM Loans l
            JOIN Customers c ON l.CustomerId = c.CustomerId
            JOIN Branches b ON l.BranchId = b.BranchId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            query += " AND l.Status = @Status";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (c.FirstName LIKE @Search OR c.LastName LIKE @Search OR b.BranchName LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                LoanId = reader.GetInt32(0),
                BorrowerName = reader.GetString(1),
                LoanAmount = reader.GetDecimal(2),
                InterestRate = reader.GetDecimal(3),
                TenureMonths = reader.GetInt32(4),
                RemainingBalance = reader.GetDecimal(5),
                Status = reader.GetString(6),
                AppliedDate = reader.GetDateTime(7),
                BranchName = reader.GetString(8),
                CustomerId = reader.GetInt32(9)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllFDsAsync(string? status, string? search)
    {
        await ServiceManager.FD.ProcessAllMaturedFDsAsync();

        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT fd.FDId, c.FirstName + ' ' + c.LastName AS CustomerName, fd.PrincipalAmount, 
                   fd.InterestRate, fd.TenureMonths, fd.MaturityAmount, fd.MaturityDate, fd.Status, fd.CreatedAt, acc.AccountNumber, c.CustomerId 
            FROM FixedDeposits fd
            JOIN Customers c ON fd.CustomerId = c.CustomerId
            JOIN Accounts acc ON fd.FundingAccountId = acc.AccountId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            query += " AND fd.Status = @Status";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (c.FirstName LIKE @Search OR c.LastName LIKE @Search OR acc.AccountNumber LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                FDId = reader.GetInt32(0),
                CustomerName = reader.GetString(1),
                PrincipalAmount = reader.GetDecimal(2),
                InterestRate = reader.GetDecimal(3),
                TenureMonths = reader.GetInt32(4),
                MaturityAmount = reader.GetDecimal(5),
                MaturityDate = reader.GetDateTime(6),
                Status = reader.GetString(7),
                CreatedAt = reader.GetDateTime(8),
                FundingAccountNumber = reader.GetString(9),
                CustomerId = reader.GetInt32(10)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllTransactionsAsync(string? type, string? status, string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT t.TransactionId, t.TransactionNumber, t.TransactionType, t.Amount, t.Status, t.Remarks, t.CreatedAt,
                   accFrom.AccountNumber AS FromAccount, accTo.AccountNumber AS ToAccount
            FROM Transactions t
            LEFT JOIN Accounts accFrom ON t.FromAccountId = accFrom.AccountId
            LEFT JOIN Accounts accTo ON t.ToAccountId = accTo.AccountId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(type) && type != "All")
        {
            query += " AND t.TransactionType = @Type";
        }
        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            query += " AND t.Status = @Status";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (t.TransactionNumber LIKE @Search OR t.Remarks LIKE @Search OR accFrom.AccountNumber LIKE @Search OR accTo.AccountNumber LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(type) && type != "All") cmd.Parameters.AddWithValue("@Type", type);
        if (!string.IsNullOrEmpty(status) && status != "All") cmd.Parameters.AddWithValue("@Status", status);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                TransactionId = reader.GetInt64(0),
                TransactionNumber = reader.GetString(1),
                TransactionType = reader.GetString(2),
                Amount = reader.GetDecimal(3),
                Status = reader.GetString(4),
                Remarks = reader.IsDBNull(5) ? "" : reader.GetString(5),
                CreatedAt = reader.GetDateTime(6),
                FromAccountNumber = reader.IsDBNull(7) ? null : reader.GetString(7),
                ToAccountNumber = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllUsersAsync(string? role, string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT u.UserId, u.Username, u.Email, u.IsLocked, u.FailedLoginCount, u.IsActive, u.CreatedAt, r.RoleName, u.CustomerId 
            FROM Users u
            JOIN Roles r ON u.RoleId = r.RoleId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(role) && role != "All")
        {
            query += " AND r.RoleName = @Role";
        }
        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (u.Username LIKE @Search OR u.Email LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(role) && role != "All") cmd.Parameters.AddWithValue("@Role", role);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                UserId = reader.GetInt32(0),
                Username = reader.GetString(1),
                Email = reader.GetString(2),
                IsLocked = reader.GetBoolean(3),
                FailedLoginCount = reader.GetInt32(4),
                IsActive = reader.GetBoolean(5),
                CreatedAt = reader.GetDateTime(6),
                RoleName = reader.GetString(7),
                CustomerId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8)
            });
        }
        return list;
    }

    public async Task<List<object>> ListAllBeneficiariesAsync(string? search)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var query = @"
            SELECT b.BeneficiaryId, c.FirstName + ' ' + c.LastName AS CreatorName, b.Nickname, b.BeneficiaryType, 
                   b.BankName, b.IFSCCode, b.IsActive, b.CreatedAt, accTarget.AccountNumber AS TargetAccountNumber, c.CustomerId 
            FROM Beneficiaries b
            JOIN Customers c ON b.CustomerId = c.CustomerId
            JOIN Accounts accTarget ON b.BeneficiaryAccountId = accTarget.AccountId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(search))
        {
            query += " AND (b.Nickname LIKE @Search OR c.FirstName LIKE @Search OR c.LastName LIKE @Search OR accTarget.AccountNumber LIKE @Search)";
        }

        using var cmd = new SqlCommand(query, conn);
        if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@Search", $"%{search}%");

        var list = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new
            {
                BeneficiaryId = reader.GetInt32(0),
                CreatorName = reader.GetString(1),
                Nickname = reader.IsDBNull(2) ? "" : reader.GetString(2),
                BeneficiaryType = reader.IsDBNull(3) ? "Internal" : reader.GetString(3),
                BankName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                IFSCCode = reader.IsDBNull(5) ? "" : reader.GetString(5),
                IsActive = reader.GetBoolean(6),
                CreatedAt = reader.GetDateTime(7),
                TargetAccountNumber = reader.GetString(8),
                CustomerId = reader.GetInt32(9)
            });
        }
        return list;
    }

    public async Task<CardResult> CloseLoanAsync(int loanId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        var cmd = new SqlCommand("UPDATE Loans SET Status = 'Closed', RemainingBalance = 0, ClosedDate = SYSUTCDATETIME() WHERE LoanId = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", loanId);
        int rows = await cmd.ExecuteNonQueryAsync();

        if (rows > 0)
        {
            var auditCmd = new SqlCommand(
                "INSERT INTO AuditLogs (Module, Action, EntityName, EntityId, Status, Details, Timestamp) " +
                "VALUES ('Loans', 'CloseLoan', 'Loans', @Id, 'Success', 'Loan closed/settled by admin.', SYSUTCDATETIME())", conn);
            auditCmd.Parameters.AddWithValue("@Id", loanId.ToString());
            await auditCmd.ExecuteNonQueryAsync();

            return new CardResult(true, "Loan successfully closed and settled.");
        }
        return new CardResult(false, "Loan not found.");
    }

    public async Task<CardResult> ApproveKycAsync(int applicationId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Get Application customerId
            var cmd = new SqlCommand("SELECT CustomerId, KycStatus FROM AccountOpeningApplications WHERE ApplicationId = @AppId", conn, transaction);
            cmd.Parameters.AddWithValue("@AppId", applicationId);
            int customerId = 0;
            string currentKycStatus = "";
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    customerId = reader.GetInt32(0);
                    currentKycStatus = reader.GetString(1);
                }
            }

            if (customerId == 0) return new CardResult(false, "Application not found.");
            if (currentKycStatus == "Approved") return new CardResult(false, "KYC has already been approved.");

            // 2. Update Application KycStatus
            var appCmd = new SqlCommand(
                "UPDATE AccountOpeningApplications SET KycStatus = 'Approved', KycReviewedAt = SYSUTCDATETIME(), KycReviewedBy = 'Admin' " +
                "WHERE ApplicationId = @AppId", conn, transaction);
            appCmd.Parameters.AddWithValue("@AppId", applicationId);
            await appCmd.ExecuteNonQueryAsync();

            // 3. Update Customer KYCStatus
            var custCmd = new SqlCommand(
                "UPDATE Customers SET KYCStatus = 'Verified', UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn, transaction);
            custCmd.Parameters.AddWithValue("@CustomerId", customerId);
            await custCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Notify
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "System", "Your KYC verification has been approved. Your account opening request is now under review.");

            return new CardResult(true, "KYC verified successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Failed to approve KYC: " + ex.Message);
        }
    }

    public async Task<CardResult> RejectKycAsync(int applicationId, string reason)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Get Application customerId
            var cmd = new SqlCommand("SELECT CustomerId, KycStatus FROM AccountOpeningApplications WHERE ApplicationId = @AppId", conn, transaction);
            cmd.Parameters.AddWithValue("@AppId", applicationId);
            int customerId = 0;
            string currentKycStatus = "";
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    customerId = reader.GetInt32(0);
                    currentKycStatus = reader.GetString(1);
                }
            }

            if (customerId == 0) return new CardResult(false, "Application not found.");

            // 2. Update Application KycStatus and OverallStatus
            var appCmd = new SqlCommand(
                "UPDATE AccountOpeningApplications SET KycStatus = 'Rejected', OverallStatus = 'Rejected', KycRejectionReason = @Reason, " +
                "KycReviewedAt = SYSUTCDATETIME(), KycReviewedBy = 'Admin' " +
                "WHERE ApplicationId = @AppId", conn, transaction);
            appCmd.Parameters.AddWithValue("@AppId", applicationId);
            appCmd.Parameters.AddWithValue("@Reason", reason);
            await appCmd.ExecuteNonQueryAsync();

            // 3. Update Customer KYCStatus
            var custCmd = new SqlCommand(
                "UPDATE Customers SET KYCStatus = 'Rejected', UpdatedAt = SYSUTCDATETIME() WHERE CustomerId = @CustomerId", conn, transaction);
            custCmd.Parameters.AddWithValue("@CustomerId", customerId);
            await custCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Notify
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "System", $"Your KYC verification was rejected. Reason: {reason}");

            return new CardResult(true, "KYC rejected successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Failed to reject KYC: " + ex.Message);
        }
    }

    public async Task<CardResult> ApproveAccountAsync(int applicationId)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Get Application details
            var cmd = new SqlCommand(
                "SELECT CustomerId, RequestedAccountType, InitialDeposit, KycStatus, AccountStatus, Currency FROM AccountOpeningApplications WHERE ApplicationId = @AppId", conn, transaction);
            cmd.Parameters.AddWithValue("@AppId", applicationId);
            
            int customerId = 0;
            string requestedAccountType = "";
            decimal initialDeposit = 0;
            string kycStatus = "";
            string accountStatus = "";
            string currency = "USD";

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    customerId = reader.GetInt32(0);
                    requestedAccountType = reader.GetString(1);
                    initialDeposit = reader.GetDecimal(2);
                    kycStatus = reader.GetString(3);
                    accountStatus = reader.GetString(4);
                    currency = reader.GetString(5);
                }
            }

            if (customerId == 0) return new CardResult(false, "Application not found.");
            if (kycStatus != "Approved") return new CardResult(false, "KYC status must be Approved before approving the bank account.");
            if (accountStatus == "Approved") return new CardResult(false, "This account opening application has already been approved.");

            // 2. Find or create branch
            int branchId = 1;
            var getBranchCmd = new SqlCommand("SELECT TOP 1 BranchId FROM Branches WHERE IsActive = 1", conn, transaction);
            var resBranch = await getBranchCmd.ExecuteScalarAsync();
            if (resBranch != null)
            {
                branchId = (int)resBranch;
            }
            else
            {
                var insertBranch = new SqlCommand(
                    "INSERT INTO Branches (BranchCode, BranchName, Address, Phone, IsActive, CreatedAt) " +
                    "VALUES ('BR001', 'Main Branch', 'Corporate Headquarters', '555-0100', 1, SYSUTCDATETIME()); " +
                    "SELECT CAST(scope_identity() AS int);", conn, transaction);
                branchId = (int)await insertBranch.ExecuteScalarAsync()!;
            }

            // 3. Generate unique AccountNumber
            var rng = new Random();
            string accountNumber;
            bool isAccUnique = false;
            do
            {
                accountNumber = "ACCT" + rng.Next(10000000, 99999999);
                var uniqueCmd = new SqlCommand("SELECT COUNT(1) FROM Accounts WHERE AccountNumber = @AccNum", conn, transaction);
                uniqueCmd.Parameters.AddWithValue("@AccNum", accountNumber);
                isAccUnique = (int)(await uniqueCmd.ExecuteScalarAsync() ?? 0) == 0;
            } while (!isAccUnique);

            decimal interestRate = requestedAccountType == "Savings" ? 4.00m : 0.00m;
            decimal minimumBalance = requestedAccountType == "Savings" ? 100.00m : 500.00m;

            var accCmd = new SqlCommand(
                "INSERT INTO Accounts (AccountNumber, CustomerId, AccountType, BranchId, Balance, MinimumBalance, InterestRate, Status, OpenedDate) " +
                "VALUES (@AccountNumber, @CustomerId, @AccountType, @BranchId, @Balance, @MinimumBalance, @InterestRate, 'Active', SYSUTCDATETIME()); " +
                "SELECT CAST(scope_identity() AS int);", conn, transaction);
            accCmd.Parameters.AddWithValue("@AccountNumber", accountNumber);
            accCmd.Parameters.AddWithValue("@CustomerId", customerId);
            accCmd.Parameters.AddWithValue("@AccountType", requestedAccountType);
            accCmd.Parameters.AddWithValue("@BranchId", branchId);
            accCmd.Parameters.AddWithValue("@Balance", initialDeposit);
            accCmd.Parameters.AddWithValue("@MinimumBalance", minimumBalance);
            accCmd.Parameters.AddWithValue("@InterestRate", interestRate);

            int newAccountId = (int)await accCmd.ExecuteScalarAsync()!;

            // 4.5. Log transaction for initial deposit
            var transNo = "TXN-DEP-INIT-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            var logCmd = new SqlCommand(
                "INSERT INTO Transactions (TransactionNumber, FromAccountId, ToAccountId, TransactionType, Amount, Status, Remarks, CreatedAt) " +
                "VALUES (@TransNo, NULL, @ToAccId, 'Deposit', @Amount, 'Success', 'Initial Account Opening Deposit', SYSUTCDATETIME())", conn, transaction);
            logCmd.Parameters.AddWithValue("@TransNo", transNo);
            logCmd.Parameters.AddWithValue("@ToAccId", newAccountId);
            logCmd.Parameters.AddWithValue("@Amount", initialDeposit);
            await logCmd.ExecuteNonQueryAsync();

            // 5. Update Application record status
            var appCmd = new SqlCommand(
                "UPDATE AccountOpeningApplications SET AccountStatus = 'Approved', OverallStatus = 'Approved', " +
                "AccountReviewedAt = SYSUTCDATETIME(), AccountReviewedBy = 'Admin' " +
                "WHERE ApplicationId = @AppId", conn, transaction);
            appCmd.Parameters.AddWithValue("@AppId", applicationId);
            await appCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Notify customer
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "System", $"Congratulations! Your bank account {accountNumber} has been approved and created successfully.");

            return new CardResult(true, $"Account opening approved successfully. Bank Account Created: {accountNumber}");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Failed to approve account opening: " + ex.Message);
        }
    }

    public async Task<CardResult> RejectAccountAsync(int applicationId, string reason)
    {
        using var conn = _db.CreateConnection() as SqlConnection;
        await conn!.OpenAsync();

        using var transaction = conn.BeginTransaction();
        try
        {
            // 1. Get Application details
            var cmd = new SqlCommand("SELECT CustomerId, KycStatus, AccountStatus FROM AccountOpeningApplications WHERE ApplicationId = @AppId", conn, transaction);
            cmd.Parameters.AddWithValue("@AppId", applicationId);
            int customerId = 0;
            string kycStatus = "";
            string accountStatus = "";
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    customerId = reader.GetInt32(0);
                    kycStatus = reader.GetString(1);
                    accountStatus = reader.GetString(2);
                }
            }

            if (customerId == 0) return new CardResult(false, "Application not found.");
            if (kycStatus != "Approved") return new CardResult(false, "KYC must be verified/approved before this operation.");

            // 2. Update Application Statuses
            var appCmd = new SqlCommand(
                "UPDATE AccountOpeningApplications SET AccountStatus = 'Rejected', OverallStatus = 'Rejected', AccountRejectionReason = @Reason, " +
                "AccountReviewedAt = SYSUTCDATETIME(), AccountReviewedBy = 'Admin' " +
                "WHERE ApplicationId = @AppId", conn, transaction);
            appCmd.Parameters.AddWithValue("@AppId", applicationId);
            appCmd.Parameters.AddWithValue("@Reason", reason);
            await appCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Notify
            await ServiceManager.Notification.SendNotificationToCustomerAsync(customerId, "System", $"Your account application was rejected. Reason: {reason}");

            return new CardResult(true, "Account application rejected successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new CardResult(false, "Failed to reject account application: " + ex.Message);
        }
    }
}

