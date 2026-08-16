using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Admin
{
    public partial class AdminDashboard : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // 1. Guard against non-admin and unauthenticated sessions
            if (Session["Token"] == null)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            string userRole = Session["UserRole"]?.ToString();
            if (userRole != "Admin")
            {
                // Force logout and redirect
                Session.Clear();
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                // Set Session login time for the client-side session ticker
                if (Session["LoginTime"] == null)
                {
                    Session["LoginTime"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                }

                // Bind login times for view
                litCurrentLogin.Text = DateTime.Now.ToString("dd MMM yyyy HH:mm");
                litLastLogin.Text = Session["LastLoginTime"] != null
                    ? Convert.ToDateTime(Session["LastLoginTime"]).ToString("dd MMM yyyy HH:mm")
                    : DateTime.Now.AddHours(-12).ToString("dd MMM yyyy HH:mm");

                LoadDashboardData();
            }
        }

        private void LoadDashboardData()
        {
            string token = Session["Token"].ToString();

            // Fetch the decision dashboard data from API
            var response = ApiClient.GetAsync<AdminDashboardResponseModel>("admin/dashboard", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                var data = response.Data;

                // 2. Today's Overview
                litTotalCustomers.Text = $"{data.Overview.TotalCustomers:N0}";
                litTodayCustomers.Text = $"{data.Overview.TodayCustomersChange}";
                boxCustChange.Attributes["class"] = data.Overview.TodayCustomersChange > 0
                    ? "overview-change-badge badge-positive"
                    : "overview-change-badge badge-neutral";

                litTotalAccounts.Text = $"{data.Overview.TotalAccounts:N0}";
                litTodayAccounts.Text = $"{data.Overview.TodayAccountsChange}";
                boxAccChange.Attributes["class"] = data.Overview.TodayAccountsChange > 0
                    ? "overview-change-badge badge-positive"
                    : "overview-change-badge badge-neutral";

                litTotalCards.Text = $"{data.Overview.TotalCards:N0}";
                litTodayCards.Text = $"{data.Overview.TodayCardsChange}";
                boxCardChange.Attributes["class"] = data.Overview.TodayCardsChange > 0
                    ? "overview-change-badge badge-positive"
                    : "overview-change-badge badge-neutral";

                litTotalLoansCount.Text = $"{data.Overview.TotalLoans:N0}";
                litTodayLoans.Text = $"{data.Overview.TodayLoansChange}";
                boxLoanChange.Attributes["class"] = data.Overview.TodayLoansChange > 0
                    ? "overview-change-badge badge-positive"
                    : "overview-change-badge badge-neutral";

                litTotalFDs.Text = $"{data.Overview.TotalFDs:N0}";
                litTodayFDs.Text = $"{data.Overview.TodayFDsChange}";
                boxFdChange.Attributes["class"] = data.Overview.TodayFDsChange > 0
                    ? "overview-change-badge badge-positive"
                    : "overview-change-badge badge-neutral";

                litTodayVolume.Text = $"\u20B9{data.Overview.TodaysTransactionsVolume:N2}";
                litTodayTxCount.Text = $"{data.Overview.TodaysTransactionsCount:N0}";

                // 3. Pending Action Center counts
                litCountKYC.Text = $"{data.PendingActions.PendingKYC}";
                litCountLoans.Text = $"{data.PendingActions.PendingLoans}";
                litCountCardRequests.Text = $"{data.PendingActions.PendingCardRequests}";
                litCountCardReplacements.Text = $"{data.PendingActions.PendingCardReplacements}";
                litCountCardUnblocks.Text = $"{data.PendingActions.PendingCardUnblocks}";
                litCountUnfreezes.Text = $"{data.PendingActions.PendingAccountUnfreezes}";
                litCountClosures.Text = $"{data.PendingActions.PendingAccountClosures}";

                // 4. Business Summary metrics
                litBusDeposits.Text = $"\u20B9{data.BusinessSummary.TotalDeposits:N2}";
                litBusLoans.Text = $"\u20B9{data.BusinessSummary.TotalLoanPortfolio:N2}";
                litBusFDs.Text = $"\u20B9{data.BusinessSummary.TotalFixedDeposits:N2}";
                litBusCards.Text = $"{data.BusinessSummary.TotalActiveCards:N0}";
                litBusAccounts.Text = $"{data.BusinessSummary.TotalActiveAccounts:N0}";

                // 5. Recent Critical Activity Audit Log Feed
                if (data.CriticalActivity != null && data.CriticalActivity.Count > 0)
                {
                    rptCriticalActivity.DataSource = data.CriticalActivity;
                    rptCriticalActivity.DataBind();
                    rptCriticalActivity.Visible = true;
                    phEmptyActivity.Visible = false;
                }
                else
                {
                    rptCriticalActivity.Visible = false;
                    phEmptyActivity.Visible = true;
                }

                // 6. System Status indicators
                litLockedUsers.Text = $"{data.SystemStatus.LockedUsersCount}";
                litFrozenAccounts.Text = $"{data.SystemStatus.FrozenAccountsCount}";
                litInactiveCustomers.Text = $"{data.SystemStatus.InactiveCustomersCount}";
                litFailedLogins.Text = $"{data.SystemStatus.FailedLoginAttemptsToday}";
                litSystemNotifs.Text = $"{data.SystemStatus.SystemNotificationsCount}";
            }
            else
            {
                // Bind zero fallbacks if api error
                BindEmptyFallbacks();
            }
        }

        private void BindEmptyFallbacks()
        {
            litTotalCustomers.Text = "0";
            litTodayCustomers.Text = "0";
            litTotalAccounts.Text = "0";
            litTodayAccounts.Text = "0";
            litTotalCards.Text = "0";
            litTodayCards.Text = "0";
            litTotalLoansCount.Text = "0";
            litTodayLoans.Text = "0";
            litTotalFDs.Text = "0";
            litTodayFDs.Text = "0";
            litTodayVolume.Text = "\u20B90.00";
            litTodayTxCount.Text = "0";

            litCountKYC.Text = "0";
            litCountLoans.Text = "0";
            litCountCardRequests.Text = "0";
            litCountCardReplacements.Text = "0";
            litCountCardUnblocks.Text = "0";
            litCountUnfreezes.Text = "0";
            litCountClosures.Text = "0";

            litBusDeposits.Text = "\u20B90.00";
            litBusLoans.Text = "\u20B90.00";
            litBusFDs.Text = "\u20B90.00";
            litBusCards.Text = "0";
            litBusAccounts.Text = "0";

            rptCriticalActivity.Visible = false;
            phEmptyActivity.Visible = true;

            litLockedUsers.Text = "0";
            litFrozenAccounts.Text = "0";
            litInactiveCustomers.Text = "0";
            litFailedLogins.Text = "0";
            litSystemNotifs.Text = "0";
        }
    }

    public class AdminDashboardResponseModel
    {
        public DashboardOverviewModel Overview { get; set; }
        public DashboardPendingActionsModel PendingActions { get; set; }
        public DashboardBusinessSummaryModel BusinessSummary { get; set; }
        public List<DashboardCriticalActivityModel> CriticalActivity { get; set; }
        public DashboardSystemStatusModel SystemStatus { get; set; }
    }

    public class DashboardOverviewModel
    {
        public int TotalCustomers { get; set; }
        public int TodayCustomersChange { get; set; }
        public int TotalAccounts { get; set; }
        public int TodayAccountsChange { get; set; }
        public int TotalCards { get; set; }
        public int TodayCardsChange { get; set; }
        public int TotalLoans { get; set; }
        public int TodayLoansChange { get; set; }
        public int TotalFDs { get; set; }
        public int TodayFDsChange { get; set; }
        public int TodaysTransactionsCount { get; set; }
        public decimal TodaysTransactionsVolume { get; set; }
    }

    public class DashboardPendingActionsModel
    {
        public int PendingKYC { get; set; }
        public int PendingLoans { get; set; }
        public int PendingCardRequests { get; set; }
        public int PendingCardReplacements { get; set; }
        public int PendingCardUnblocks { get; set; }
        public int PendingAccountUnfreezes { get; set; }
        public int PendingAccountClosures { get; set; }
    }

    public class DashboardBusinessSummaryModel
    {
        public decimal TotalDeposits { get; set; }
        public decimal TotalLoanPortfolio { get; set; }
        public decimal TotalFixedDeposits { get; set; }
        public int TotalActiveCards { get; set; }
        public int TotalActiveAccounts { get; set; }
    }

    public class DashboardCriticalActivityModel
    {
        public DateTime Timestamp { get; set; }
        public string Actor { get; set; }
        public string Module { get; set; }
        public string Action { get; set; }
        public string Status { get; set; }
    }

    public class DashboardSystemStatusModel
    {
        public int LockedUsersCount { get; set; }
        public int FrozenAccountsCount { get; set; }
        public int InactiveCustomersCount { get; set; }
        public int FailedLoginAttemptsToday { get; set; }
        public int SystemNotificationsCount { get; set; }
    }
}