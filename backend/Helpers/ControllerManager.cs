using asp.Controllers.Admin;
using asp.Controllers.Auth;
using asp.Controllers.Customer;

namespace asp.Helpers;

public static class ControllerManager
{
    public static AdminController Admin { get; private set; } = null!;
    public static AccountController Account { get; private set; } = null!;
    public static AuthController Auth { get; private set; } = null!;
    public static BeneficiaryController Beneficiary { get; private set; } = null!;
    public static CustomerController Customer { get; private set; } = null!;
    public static NotificationController Notification { get; private set; } = null!;
    public static ProfileController Profile { get; private set; } = null!;
    public static StatementController Statement { get; private set; } = null!;
    public static TransactionController Transaction { get; private set; } = null!;
    public static AuditController Audit { get; private set; } = null!;
    public static CardController Card { get; private set; } = null!;
    public static LoanController Loan { get; private set; } = null!;
    public static FDController FD { get; private set; } = null!;

    public static void Initialize()
    {
        Admin = new AdminController();
        Account = new AccountController();
        Auth = new AuthController();
        Beneficiary = new BeneficiaryController();
        Customer = new CustomerController();
        Notification = new NotificationController();
        Profile = new ProfileController();
        Statement = new StatementController();
        Transaction = new TransactionController();
        Audit = new AuditController();
        Card = new CardController();
        Loan = new LoanController();
        FD = new FDController();
    }
}
