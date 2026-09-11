using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class Loans : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["Token"] == null)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            // Always ensure options are loaded for postbacks to prevent empty selected values
            LoadFundingAccounts();
            LoadApplyDisbursementAccounts();

            if (!IsPostBack)
            {
                InitializeLoansPage();
            }
        }

        private void InitializeLoansPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            LoadLoansList();
            LoadFundingAccounts();
            LoadApplyDisbursementAccounts();

            // Populate Loan Type dropdown for Request form
            ddlApplyType.Items.Clear();
            ddlApplyType.Items.Add(new ListItem("Personal Loan (10.5% Interest)", "Personal"));
            ddlApplyType.Items.Add(new ListItem("Vehicle Loan (8.5% Interest)", "Vehicle"));
            ddlApplyType.Items.Add(new ListItem("Education Loan (6.0% Interest)", "Education"));

            // Populate Tenure Options
            ddlApplyTenure.Items.Clear();
            ddlApplyTenure.Items.Add(new ListItem("12 Months", "12"));
            ddlApplyTenure.Items.Add(new ListItem("24 Months", "24"));
            ddlApplyTenure.Items.Add(new ListItem("36 Months", "36"));
            ddlApplyTenure.Items.Add(new ListItem("60 Months", "60"));
        }

        private void LoadLoansList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedLoanIdStr = Session["SelectedLoanId"]?.ToString();

            var response = ApiClient.GetAsync<List<LoanDto>>($"loans/history/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<LoanDisplayItem>();
            bool hasLoans = false;

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                hasLoans = true;
                foreach (var l in response.Data)
                {
                    bool isSel = (l.LoanId.ToString() == selectedLoanIdStr);

                    // Calculate Monthly EMI: (Principal + Total Interest) / Tenure
                    decimal totalInterest = l.LoanAmount * l.InterestRate * (l.TenureMonths / 12.0m) / 100.0m;
                    decimal totalDebt = l.LoanAmount + totalInterest;
                    decimal emiAmount = l.TenureMonths > 0 ? Math.Round(totalDebt / l.TenureMonths, 2) : 0m;

                    string typeStr = "Personal Loan";
                    if (l.InterestRate == 8.5m || l.InterestRate == 8.50m) typeStr = "Vehicle Loan";
                    else if (l.InterestRate == 6.0m || l.InterestRate == 6.00m) typeStr = "Education Loan";

                    displayList.Add(new LoanDisplayItem
                    {
                        LoanId = l.LoanId,
                        LoanType = typeStr,
                        OriginalAmount = l.LoanAmount,
                        RemainingBalance = l.RemainingBalance,
                        InterestRate = l.InterestRate,
                        TenureMonths = l.TenureMonths,
                        MonthlyEMI = emiAmount,
                        Status = l.Status == "Closed" ? "Paid" : (l.Status == "Active" ? "Approved" : l.Status),
                        IsSelected = isSel,
                        AppliedDate = l.AppliedDate,
                        ApprovedDate = l.ApprovedDate
                    });
                }

                // Fallback default selection
                if (string.IsNullOrEmpty(selectedLoanIdStr))
                {
                    selectedLoanIdStr = displayList[0].LoanId.ToString();
                    Session["SelectedLoanId"] = selectedLoanIdStr;
                    displayList[0].IsSelected = true;
                }
            }

            pnlEmptyState.Visible = !hasLoans;
            pnlLoansWorkspace.Visible = hasLoans;

            bool hasPendingLoan = false;
            int activeLoansCount = 0;
            int pendingLoansCount = 0;
            if (response.Success && response.Data != null)
            {
                hasPendingLoan = response.Data.Any(l => l.Status == "Applied" || l.Status == "Pending");
                activeLoansCount = response.Data.Count(l => l.Status == "Active" || l.Status == "Approved");
                pendingLoansCount = response.Data.Count(l => l.Status == "Applied" || l.Status == "Pending");
            }
            int totalLoansCount = activeLoansCount + pendingLoansCount;

            if (totalLoansCount >= 5)
            {
                btnOpenApplyModal.Visible = false;
                btnOpenApplyModalEmpty.Visible = false;
            }
            else
            {
                btnOpenApplyModal.Visible = true;
                btnOpenApplyModalEmpty.Visible = true;

                btnOpenApplyModal.Enabled = !hasPendingLoan;
                btnOpenApplyModalEmpty.Enabled = !hasPendingLoan;

                if (hasPendingLoan)
                {
                    btnOpenApplyModal.Text = "Pending Approval";
                    btnOpenApplyModal.ToolTip = "You currently have a loan application pending review.";
                    btnOpenApplyModalEmpty.Text = "Pending Approval";
                    btnOpenApplyModalEmpty.ToolTip = "You currently have a loan application pending review.";
                }
                else
                {
                    btnOpenApplyModal.Text = "+ Apply for Loan";
                    btnOpenApplyModal.ToolTip = "";
                    btnOpenApplyModalEmpty.Text = "Apply for New Loan";
                    btnOpenApplyModalEmpty.ToolTip = "";
                }
            }

            if (hasLoans)
            {
                rptLoans.DataSource = displayList;
                rptLoans.DataBind();

                // Bind Details, EMI Schedules and Pay EMI form for selected loan
                var selected = displayList.FirstOrDefault(l => l.LoanId.ToString() == selectedLoanIdStr);
                if (selected != null)
                {
                    if (selected.Status == "Applied" || selected.Status == "Pending")
                    {
                        pnlActiveLoanView.Visible = false;
                        pnlPendingLoanView.Visible = true;
                        pnlRejectedLoanView.Visible = false;

                        litPendingMsg.Text = $"Your loan application for LN-{selected.LoanId.ToString().PadLeft(6, '0')} (Original Principal: \u20B9{selected.OriginalAmount:N2}) was submitted successfully on {selected.AppliedDate:dd MMM yyyy} and is currently under review by the administrator. Once approved, the details and EMI schedules will be shown here.";
                    }
                    else if (selected.Status == "Rejected")
                    {
                        pnlActiveLoanView.Visible = false;
                        pnlPendingLoanView.Visible = false;
                        pnlRejectedLoanView.Visible = true;

                        // Fetch detailed loan to get RejectionReason if available
                        string rejectionReason = "No reason provided by the administrator.";
                        try
                        {
                            var detailsRes = ApiClient.GetAsync<LoanDto>($"loans/{selected.LoanId}", token).GetAwaiter().GetResult();
                            if (detailsRes.Success && detailsRes.Data != null && !string.IsNullOrEmpty(detailsRes.Data.RejectionReason))
                            {
                                rejectionReason = detailsRes.Data.RejectionReason;
                            }
                        }
                        catch { }

                        litRejectedMsg.Text = $"This loan request (LN-{selected.LoanId.ToString().PadLeft(6, '0')}) has been rejected by the administrator.<br/><br/><strong style='color: var(--text-primary);'>Reason for Rejection:</strong> {rejectionReason}";
                    }
                    else
                    {
                        pnlActiveLoanView.Visible = true;
                        pnlPendingLoanView.Visible = false;
                        pnlRejectedLoanView.Visible = false;

                        // 1. Details Bind
                        litSelLoanId.Text = "LN-" + selected.LoanId.ToString().PadLeft(6, '0');
                        litSelLoanType.Text = selected.LoanType;
                        litSelStatus.Text = selected.Status;
                        litSelOriginal.Text = $"\u20B9{selected.OriginalAmount:N2}";
                        litSelRemaining.Text = $"\u20B9{selected.RemainingBalance:N2}";
                        litSelRate.Text = $"{selected.InterestRate:N2}%";
                        litSelEMI.Text = $"\u20B9{selected.MonthlyEMI:N2}";
                        litSelStart.Text = selected.AppliedDate.ToString("dd MMM yyyy");
                        litSelEnd.Text = selected.ApprovedDate.HasValue
                            ? selected.ApprovedDate.Value.AddMonths(selected.TenureMonths).ToString("dd MMM yyyy")
                            : "N/A";

                        // Progress Calculation
                        decimal totalDebt = selected.OriginalAmount + (selected.OriginalAmount * selected.InterestRate * (selected.TenureMonths / 12.0m) / 100.0m);
                        decimal paidAmount = Math.Max(0m, totalDebt - selected.RemainingBalance);
                        decimal progressPercent = totalDebt > 0 ? (paidAmount / totalDebt) * 100.0m : 0m;

                        if (selected.RemainingBalance == 0 || selected.Status == "Closed" || selected.Status == "Paid")
                        {
                            progressPercent = 100.00m;
                        }
                        else
                        {
                            if (progressPercent >= 100.00m)
                            {
                                progressPercent = 99.99m;
                            }
                            else if (progressPercent < 0m)
                            {
                                progressPercent = 0m;
                            }
                        }

                        string progressStr = progressPercent.ToString("F2");
                        string remainingStr = (100.00m - progressPercent).ToString("F2");

                        litProgressPercent.Text = $"{progressStr}%";
                        litProgressRemaining.Text = $"{remainingStr}%";
                        litProgressBarFill.Text = $"<div class=\"progress-bar-fill\" style=\"width: {progressStr}%; height: 8px; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); border-radius: 4px;\"></div>";

                        // Hide Pay EMI button if loan is fully paid / closed
                        btnOpenPayEmiModal.Visible = selected.Status != "Closed" && selected.Status != "Paid" && selected.RemainingBalance > 0;

                        // 2. Schedule & Next Due Bind
                        var schedRes = ApiClient.GetAsync<List<EmiScheduleItem>>($"loans/{selected.LoanId}/schedule", token).GetAwaiter().GetResult();
                        if (schedRes.Success && schedRes.Data != null && schedRes.Data.Count > 0)
                        {
                            var nextPending = schedRes.Data.FirstOrDefault(s => s.Status == "Pending");
                            var paidList = schedRes.Data.Where(s => s.Status == "Paid").ToList();

                            litNextEMIAmount.Text = nextPending != null ? $"\u20B9{nextPending.EMIAmount:N2}" : "\u20B90.00";
                            litNextDueDate.Text = nextPending != null ? nextPending.DueDate.ToString("dd MMM yyyy") : "N/A";
                            litRemainingInstallments.Text = schedRes.Data.Count(s => s.Status == "Pending").ToString();

                            litLastEMIPaid.Text = paidList.Count > 0
                                ? paidList.OrderByDescending(p => p.DueDate).First().DueDate.ToString("dd MMM yyyy")
                                : "None";

                            // Pre-fill Pay EMI input textbox
                            if (nextPending != null)
                            {
                                txtPayEMIAmount.Text = nextPending.EMIAmount.ToString("F2");
                            }
                            else
                            {
                                txtPayEMIAmount.Text = "0.00";
                            }
                        }
                        else
                        {
                            litNextEMIAmount.Text = $"\u20B9{selected.MonthlyEMI:N2}";
                            litNextDueDate.Text = "15th Next Month";
                            litRemainingInstallments.Text = selected.TenureMonths.ToString();
                            litLastEMIPaid.Text = "None";
                            txtPayEMIAmount.Text = selected.MonthlyEMI.ToString("F2");
                        }
                    }
                }
            }
        }

        private void LoadFundingAccounts(bool forceRefresh = false)
        {
            if (!forceRefresh && ddlFundingAccount.Items.Count > 0) return;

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

        private void LoadApplyDisbursementAccounts(bool forceRefresh = false)
        {
            if (!forceRefresh && ddlApplyDisbursementAccount.Items.Count > 0) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlApplyDisbursementAccount.Items.Clear();

            if (response.Success && response.Data != null)
            {
                foreach (var acc in response.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "Fixed Deposit")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Balance: \u20B9{acc.Balance:N2}";
                        ddlApplyDisbursementAccount.Items.Add(new ListItem(text, acc.AccountId.ToString()));
                    }
                }
            }
        }

        protected void rptLoans_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectLoan")
            {
                Session["SelectedLoanId"] = e.CommandArgument.ToString();
                LoadLoansList();
            }
        }

        protected void btnPayEMI_Click(object sender, EventArgs e)
        {
            Page.Validate("PayEmiGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedLoanIdStr = Session["SelectedLoanId"]?.ToString();
            if (string.IsNullOrEmpty(selectedLoanIdStr))
            {
                ShowErrorMessage("Please select an active loan card context first.");
                return;
            }

            string fundingIdStr = ddlFundingAccount.SelectedValue;
            string amountStr = txtPayEMIAmount.Text.Trim();

            if (string.IsNullOrEmpty(fundingIdStr))
            {
                ShowErrorMessage("Please select an active Checking or Savings funding account.");
                return;
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid payment amount greater than \u20B90.");
                return;
            }

            int loanId = Convert.ToInt32(selectedLoanIdStr);
            int fundingAccountId = Convert.ToInt32(fundingIdStr);
            string token = Session["Token"].ToString();

            // Fetch loan details to validate remaining balance
            var loanDetailsRes = ApiClient.GetAsync<LoanDto>($"loans/{loanId}", token).GetAwaiter().GetResult();
            if (!loanDetailsRes.Success || loanDetailsRes.Data == null)
            {
                ShowErrorMessage("Failed to retrieve loan details. Please try again.");
                return;
            }

            if (amount > loanDetailsRes.Data.RemainingBalance)
            {
                ShowErrorMessage($"Payment amount cannot exceed the total remaining outstanding balance of \u20B9{loanDetailsRes.Data.RemainingBalance:N2}.");
                return;
            }

            var payload = new
            {
                AccountId = fundingAccountId,
                Amount = amount
            };

            var response = ApiClient.PostAsync<object, object>($"loans/{loanId}/pay-emi", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("EMI Repayment installment processed successfully!");
                pnlPayEmiModal.Visible = false;
                LoadLoansList();
                LoadFundingAccounts();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to process EMI repayment.");
            }
        }

        protected void btnOpenPayEmiModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlPayEmiModal.Visible = true;
            LoadFundingAccounts();
        }

        protected void btnCancelPayEmiModal_Click(object sender, EventArgs e)
        {
            pnlPayEmiModal.Visible = false;
        }

        protected void btnOpenApplyModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlApplyLoanModal.Visible = true;

            txtApplyAmount.Text = "10000";
            if (ddlApplyType.Items.Count > 0) ddlApplyType.SelectedIndex = 0;
            if (ddlApplyTenure.Items.Count > 0) ddlApplyTenure.SelectedIndex = 0;

            // Load disbursement accounts
            LoadApplyDisbursementAccounts(forceRefresh: true);
        }

        protected void btnCancelApplyModal_Click(object sender, EventArgs e)
        {
            pnlApplyLoanModal.Visible = false;
        }

        protected void btnApplyLoan_Click(object sender, EventArgs e)
        {
            Page.Validate("ApplyLoanGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string type = ddlApplyType.SelectedValue;
            string amountStr = txtApplyAmount.Text.Trim();
            string tenureStr = ddlApplyTenure.SelectedValue;
            string disbursementAccIdStr = ddlApplyDisbursementAccount.SelectedValue;

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid loan request amount.");
                return;
            }

            if (string.IsNullOrEmpty(disbursementAccIdStr) || !int.TryParse(disbursementAccIdStr, out int disbursementAccountId))
            {
                ShowErrorMessage("Please select a valid disbursement destination account.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int tenureMonths = Convert.ToInt32(tenureStr);

            // Fetch Interest Rate based on Loan Type
            decimal rate = 10.5m; // Personal Loan default
            if (type == "Vehicle") rate = 8.5m;
            else if (type == "Education") rate = 6.0m;

            var payload = new
            {
                CustomerId = customerId,
                BranchId = 1, // Default BranchId
                LoanAmount = amount,
                InterestRate = rate,
                TenureMonths = tenureMonths,
                DisbursementAccountId = disbursementAccountId
            };

            var response = ApiClient.PostAsync<object, object>("loans/apply", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Loan Application submitted successfully! Status: Pending Approval. Our branch will review this shortly.");
                txtApplyAmount.Text = "10000";
                pnlApplyLoanModal.Visible = false;
                LoadLoansList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to submit loan application.");
            }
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

    public class LoanDisplayItem
    {
        public int LoanId { get; set; }
        public string LoanType { get; set; }
        public decimal OriginalAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MonthlyEMI { get; set; }
        public string Status { get; set; }
        public bool IsSelected { get; set; }
        public DateTime AppliedDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
    }

    public class EmiScheduleItem
    {
        public int EMIId { get; set; }
        public int EMINumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal EMIAmount { get; set; }
        public string Status { get; set; }
        public DateTime? PaidDate { get; set; }
    }
}