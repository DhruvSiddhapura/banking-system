using asp.Services.Admin;
using asp.Services.Auth;
using asp.Services.Customer;

namespace asp.Helpers;

public static class ServiceManager
{
    private static DbConnection? _db;
    private static JwtHelper? _jwt;
    public static DbConnection Db => _db!;

    public static AdminService Admin { get; private set; } = null!;
    public static AccountService Account { get; private set; } = null!;
    public static AuthService Auth { get; private set; } = null!;
    public static BeneficiaryService Beneficiary { get; private set; } = null!;
    public static CustomerService Customer { get; private set; } = null!;
    public static NotificationService Notification { get; private set; } = null!;
    public static ProfileService Profile { get; private set; } = null!;
    public static StatementService Statement { get; private set; } = null!;
    public static TransactionService Transaction { get; private set; } = null!;
    public static AuditService Audit { get; private set; } = null!;
    public static CardService Card { get; private set; } = null!;
    public static LoanService Loan { get; private set; } = null!;
    public static FDService FD { get; private set; } = null!;

    public static void Initialize(IConfiguration configuration)
    {
        if (_db != null) return;

        _db = new DbConnection(configuration);
        _jwt = new JwtHelper(configuration);

        Admin = new AdminService(_db);
        Account = new AccountService(_db);
        Auth = new AuthService(_db, _jwt);
        Beneficiary = new BeneficiaryService(_db);
        Customer = new CustomerService(_db);
        Notification = new NotificationService(_db);
        Profile = new ProfileService(_db);
        Statement = new StatementService(_db);
        Transaction = new TransactionService(_db);
        Audit = new AuditService(_db);
        Card = new CardService(_db);
        Loan = new LoanService(_db);
        FD = new FDService(_db);
    }
}
