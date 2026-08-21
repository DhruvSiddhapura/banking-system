using asp.Controllers.Admin;

namespace asp.Helpers;

public static class ControllerManager
{
    public static AdminController Admin { get; private set; } = null!;
    public static AccountController Account { get; private set; } = null!;
    public static AuthController Auth { get; private set; } = null!;
    public static BeneficiaryController Beneficiary { get; private set; } = null!;


    public static void Initialize()
    {
        Admin = new AdminController();
        Account = new AccountController();
        Auth = new AuthController();
        Beneficiary = new BeneficiaryController();
    }
}
