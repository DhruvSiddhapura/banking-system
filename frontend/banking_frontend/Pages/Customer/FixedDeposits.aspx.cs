using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class FixedDeposits : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["Token"] == null)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                InitializeFixedDepositsPage();
            }
        }

        private void InitializeFixedDepositsPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            LoadFundingAccounts();
            LoadFDTenures();
            LoadFDsList();
        }

        private void LoadFundingAccounts()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlFundingAccount.Items.Clear();

            if (response.Success && response.Data != null)
            {
                foreach (var acc in response.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "Fixed Deposit")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Balance: \u20B9{acc.Balance:N2}";
                        ddlFundingAccount.Items.Add(new ListItem(text, acc.AccountId.ToString()));
                    }
                }
            }
        }

        private void LoadFDTenures()
        {
            ddlFDTenure.Items.Clear();
            ddlFDTenure.Items.Add(new ListItem("12 Months @ 6.50% APY", "12"));
            ddlFDTenure.Items.Add(new ListItem("24 Months @ 7.00% APY", "24"));
            ddlFDTenure.Items.Add(new ListItem("36 Months @ 7.50% APY", "36"));
            ddlFDTenure.Items.Add(new ListItem("60 Months @ 8.00% APY", "60"));
        }

        private void LoadFDsList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();

            var response = ApiClient.GetAsync<List<FDDto>>($"fds/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<FDDisplayItem>();
            bool hasFDs = false;

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                hasFDs = true;
                foreach (var f in response.Data)
                {
                    bool isSel = (f.FDId.ToString() == selectedFDIdStr);

                    // Estimate Current Value based on elapsed time: Principal + Interest accrued today
                    double totalDays = (f.MaturityDate - f.CreatedAt).TotalDays;
                    double elapsedDays = Math.Min(totalDays, (DateTime.UtcNow - f.CreatedAt).TotalDays);
                    if (elapsedDays < 0) elapsedDays = 0;

                    decimal totalInterest = f.MaturityAmount - f.PrincipalAmount;
                    decimal interestAccrued = totalDays > 0
                        ? Math.Round(totalInterest * (decimal)(elapsedDays / totalDays), 2)
                        : 0m;

                    decimal currentValue = f.PrincipalAmount + interestAccrued;

                    displayList.Add(new FDDisplayItem
                    {
                        FDId = f.FDId,
                        PrincipalAmount = f.PrincipalAmount,
                        InterestRate = f.InterestRate,
                        TenureMonths = f.TenureMonths,
                        MaturityAmount = f.MaturityAmount,
                        MaturityDate = f.MaturityDate,
                        Status = f.Status,
                        AutoRenewal = f.AutoRenewal,
                        CreatedAt = f.CreatedAt,
                        CurrentValue = currentValue,
                        InterestEarned = interestAccrued,
                        IsSelected = isSel
                    });
                }

                // Fallback default selection
                if (string.IsNullOrEmpty(selectedFDIdStr))
                {
                    selectedFDIdStr = displayList[0].FDId.ToString();
                    Session["SelectedFDId"] = selectedFDIdStr;
                    displayList[0].IsSelected = true;
                }
            }

            pnlEmptyState.Visible = !hasFDs;
            pnlFDWorkspace.Visible = hasFDs;

            if (hasFDs)
            {
                rptFDs.DataSource = displayList;
                rptFDs.DataBind();

                // Bind Details & Performance analytics for selected FD
                var selected = displayList.FirstOrDefault(f => f.FDId.ToString() == selectedFDIdStr);
                if (selected != null)
                {
                    // 1. Details Workspace Binds
                    litSelFDId.Text = "FD-" + selected.FDId.ToString().PadLeft(6, '0');
                    litSelLinkedAccount.Text = "Savings Context";
                    litSelCreatedDate.Text = selected.CreatedAt.ToString("dd MMM yyyy");
                    litSelStatus.Text = selected.Status;
                    litSelPrincipal.Text = $"\u20B9{selected.PrincipalAmount:N2}";
                    litSelCurrentVal.Text = $"\u20B9{selected.CurrentValue:N2}";
                    litSelInterestEarned.Text = $"\u20B9{selected.InterestEarned:N2}";
                    litSelRate.Text = $"{selected.InterestRate:N2}% APY";
                    litSelMaturityDate.Text = selected.MaturityDate.ToString("dd MMM yyyy");
                    litSelTenure.Text = $"{selected.TenureMonths} Months";
                    litSelAutoRenewal.Text = selected.AutoRenewal ? "Enabled" : "Disabled";

                    double totalDays = (selected.MaturityDate - selected.CreatedAt).TotalDays;
                    double elapsedDays = Math.Min(totalDays, (DateTime.UtcNow - selected.CreatedAt).TotalDays);
                    if (elapsedDays < 0) elapsedDays = 0;
                    double remaining = Math.Max(0, totalDays - elapsedDays);
                    litSelRemainingDays.Text = $"{Math.Ceiling(remaining)} Days";

                    // 2. Performance Workspace Binds
                    litPerfPrincipal.Text = $"\u20B9{selected.PrincipalAmount:N2}";
                    litPerfInterestEarned.Text = $"\u20B9{selected.InterestEarned:N2}";
                    litPerfCurrentValue.Text = $"\u20B9{selected.CurrentValue:N2}";
                    litPerfMaturityValue.Text = $"\u20B9{selected.MaturityAmount:N2}";

                    int progressPercent = totalDays > 0 ? (int)Math.Round((elapsedDays / totalDays) * 100.0) : 0;
                    if (progressPercent > 100) progressPercent = 100;
                    litTimeElapsedPercent.Text = $"{progressPercent}%";
                    litTimeElapsedBar.Text = $"<div class=\"progress-bar-fill\" style=\"width: {progressPercent}%; height: 8px; background: linear-gradient(135deg, var(--accent-success), var(--accent-hover)); border-radius: 4px;\"></div>";

                    // 3. Set Timeline state styles
                    litTimelineState.Text = GetTimelineHtml(selected.Status, progressPercent);

                    // 4. Set Contextual Actions Visibility
                    phActiveActions.Visible = (selected.Status == "Active");
                    phMaturedActions.Visible = (selected.Status == "Matured");
                    phClosedActions.Visible = (selected.Status == "Closed" || selected.Status == "Settled");

                    // 5. Lifecycle History bind
                    BindFDHistory(selected);
                }
            }
        }

        private string GetTimelineHtml(string status, int progressPercent)
        {
            string class1 = "timeline-dot active-success";
            string class2 = progressPercent > 0 && status != "Closed" ? "timeline-dot active-primary" : "timeline-dot";
            string class3 = progressPercent >= 100 || status == "Matured" ? "timeline-dot active-primary" : "timeline-dot";
            string class4 = status == "Closed" || status == "Settled" ? "timeline-dot active-danger" : "timeline-dot";

            string step1Active = "completed";
            string step2Active = progressPercent > 0 && status != "Closed" ? "completed" : "";
            string step3Active = progressPercent >= 100 || status == "Matured" ? "completed" : "";
            string step4Active = status == "Closed" || status == "Settled" ? "completed" : "";

            return $@"
                <div class='timeline-track'>
                    <div class='timeline-step {step1Active}'>
                        <div class='{class1}'></div>
                        <span class='timeline-label'>Opened</span>
                    </div>
                    <div class='timeline-step {step2Active}'>
                        <div class='{class2}'></div>
                        <span class='timeline-label'>Accruing</span>
                    </div>
                    <div class='timeline-step {step3Active}'>
                        <div class='{class3}'></div>
                        <span class='timeline-label'>Maturity Date</span>
                    </div>
                    <div class='timeline-step {step4Active}'>
                        <div class='{class4}'></div>
                        <span class='timeline-label'>Settled / Closed</span>
                    </div>
                </div>";
        }

        private void BindFDHistory(FDDisplayItem fd)
        {
            var logs = new List<FDHistoryLog>();
            logs.Add(new FDHistoryLog
            {
                Date = fd.CreatedAt.ToString("dd MMM yyyy"),
                Event = "Created",
                Description = "Fixed Deposit account created.",
                Amount = $"+\u20B9{fd.PrincipalAmount:N2}"
            });

            if (fd.Status == "Closed" || fd.Status == "Settled")
            {
                logs.Add(new FDHistoryLog
                {
                    Date = fd.MaturityDate.ToString("dd MMM yyyy"),
                    Event = "Matured",
                    Description = "Fixed Deposit reached maturity date.",
                    Amount = $"+\u20B9{fd.MaturityAmount:N2}"
                });
                logs.Add(new FDHistoryLog
                {
                    Date = fd.MaturityDate.ToString("dd MMM yyyy"),
                    Event = "Settled",
                    Description = "Funds credited back to savings account.",
                    Amount = $"-\u20B9{fd.MaturityAmount:N2}"
                });
            }
            else
            {
                logs.Add(new FDHistoryLog
                {
                    Date = "Today",
                    Event = "Interest Credited",
                    Description = "Accrued interest updated.",
                    Amount = $"+\u20B9{fd.InterestEarned:N2}"
                });
            }

            gvFDHistory.DataSource = logs;
            gvFDHistory.DataBind();
        }

        protected void rptFDs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectFD")
            {
                Session["SelectedFDId"] = e.CommandArgument.ToString();
                LoadFDsList();
            }
        }

        protected void btnOpenFDModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlCreateFDModal.Visible = true;

            txtFDPrincipal.Text = "";
            chkAutoRenewal.Checked = false;
            if (ddlFundingAccount.Items.Count > 0) ddlFundingAccount.SelectedIndex = 0;
            if (ddlFDTenure.Items.Count > 0) ddlFDTenure.SelectedIndex = 0;
        }

        protected void btnCancelFDModal_Click(object sender, EventArgs e)
        {
            pnlCreateFDModal.Visible = false;
        }

        protected void btnCreateFD_Click(object sender, EventArgs e)
        {
            Page.Validate("CreateFDGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string fundingIdStr = ddlFundingAccount.SelectedValue;
            string principalStr = txtFDPrincipal.Text.Trim();
            string tenureStr = ddlFDTenure.SelectedValue;
            bool autoRenewal = chkAutoRenewal.Checked;

            if (string.IsNullOrEmpty(fundingIdStr))
            {
                ShowErrorMessage("An active checking or savings funding account is required.");
                return;
            }

            if (string.IsNullOrEmpty(principalStr) || !decimal.TryParse(principalStr, out decimal principal) || principal < 1000)
            {
                ShowErrorMessage("The minimum investment amount for a Fixed Deposit is \u20B91,000.");
                return;
            }

            int fundingAccountId = Convert.ToInt32(fundingIdStr);
            int tenure = Convert.ToInt32(tenureStr);

            // Interest Rates matching the guidelines
            decimal interestRate = 6.50m;
            if (tenure == 24) interestRate = 7.00m;
            else if (tenure == 36) interestRate = 7.50m;
            else if (tenure == 60) interestRate = 8.00m;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                CustomerId = customerId,
                FundingAccountId = fundingAccountId,
                BranchId = 1,
                PrincipalAmount = principal,
                InterestRate = interestRate,
                TenureMonths = tenure,
                AutoRenewal = autoRenewal
            };

            var response = ApiClient.PostAsync<object, object>("fds/create", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Fixed Deposit investment successfully provisioned!");
                txtFDPrincipal.Text = "";
                chkAutoRenewal.Checked = false;
                pnlCreateFDModal.Visible = false;

                LoadFundingAccounts();
                LoadFDsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to provision Fixed Deposit.");
            }
        }

        protected void btnLiquidateFD_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"fds/{fdId}/close", null, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Fixed Deposit liquidated. Principal & earned interest credited back to savings account.");
                LoadFundingAccounts();
                LoadFDsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to close Fixed Deposit early.");
            }
        }

        protected void btnToggleAutoRenewal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            string token = Session["Token"].ToString();

            var response = ApiClient.PutAsync<object, object>($"fds/{fdId}/toggle-renewal", null, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Fixed Deposit Auto-Renewal settings successfully toggled!");
                LoadFundingAccounts();
                LoadFDsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to toggle Auto-Renewal settings.");
            }
        }

        protected string GetEventBadgeClass(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return "account-type-badge badge-savings";

            string ev = eventName.ToLower();
            if (ev.Contains("created") || ev.Contains("deposit") || ev.Contains("interest") || ev.Contains("credit") || ev.Contains("renew"))
                return "account-type-badge badge-fd";

            if (ev.Contains("withdraw") || ev.Contains("close") || ev.Contains("liquidate") || ev.Contains("settle") || ev.Contains("penalty"))
                return "account-type-badge badge-danger";

            return "account-type-badge badge-current";
        }

        protected string GetDeltaStyle(string amount)
        {
            if (string.IsNullOrEmpty(amount)) return "";
            if (amount.Contains("+")) return "color: var(--accent-success); font-weight: 700;";
            if (amount.Contains("-")) return "color: var(--accent-danger); font-weight: 700;";
            return "color: var(--text-primary); font-weight: 600;";
        }

        private void ShowErrorMessage(string msg)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(msg);
        }

        private void ShowSuccessMessage(string msg)
        {
            pnlSuccess.Visible = true;
            litSuccessMsg.Text = HttpUtility.HtmlEncode(msg);
        }
    }

    public class FDDisplayItem
    {
        public int FDId { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MaturityAmount { get; set; }
        public DateTime MaturityDate { get; set; }
        public string Status { get; set; }
        public bool AutoRenewal { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal InterestEarned { get; set; }
        public bool IsSelected { get; set; }
    }

    public class FDHistoryLog
    {
        public string Date { get; set; }
        public string Event { get; set; }
        public string Description { get; set; }
        public string Amount { get; set; }
    }
}