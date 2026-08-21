using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class Dashboard : System.Web.UI.Page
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
                LoadDashboardDetails();
            }
        }

        private void LoadDashboardDetails()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlAppError.Visible = false;
            pnlAppSuccess.Visible = false;

            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            // 1. Fetch application status to verify if they have an active/approved application
            var appResponse = ApiClient.GetAsync<AccountOpeningApplicationDto>($"customers/{customerId}/application", token).GetAwaiter().GetResult();
            if (appResponse.Success && appResponse.Data != null && appResponse.Data.OverallStatus != "Approved")
            {
                var accountsRes = ApiClient.GetAsync<System.Collections.Generic.List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                bool hasActiveAccount = false;
                if (accountsRes.Success && accountsRes.Data != null)
                {
                    foreach (var acc in accountsRes.Data)
                    {
                        if (acc.Status == "Active")
                        {
                            hasActiveAccount = true;
                            break;
                        }
                    }
                }

                if (!hasActiveAccount)
                {
                    phPendingApplication.Visible = true;
                    phNormalDashboard.Visible = false;

                    var master = this.Master as banking_frontend.Layouts.Customer;
                    if (master != null)
                    {
                        master.IsApplicationPending = true;
                    }

                    var app = appResponse.Data;
                    litAppNumber.Text = app.ApplicationNumber;

                    lblOverallStatus.InnerText = app.OverallStatus.ToUpper();
                    if (app.OverallStatus == "Rejected")
                    {
                        lblOverallStatus.Attributes["class"] = "account-type-badge badge-checking";
                        pnlRejectionDetails.Visible = true;
                        litRejectionReason.Text = HttpUtility.HtmlEncode(!string.IsNullOrEmpty(app.KycRejectionReason) ? app.KycRejectionReason : app.AccountRejectionReason);

                        if (!IsPostBack)
                        {
                            txtResubmitPan.Text = app.PanNumber;
                            txtResubmitAadhaar.Text = app.AadhaarNumber;
                            txtResubmitDL.Text = app.DrivingLicenceNumber;
                            txtResubmitPassport.Text = app.PassportNumber;
                        }
                    }
                    else
                    {
                        lblOverallStatus.Attributes["class"] = "account-type-badge badge-current";
                        pnlRejectionDetails.Visible = false;
                    }

                    litAppSubDate.Text = app.SubmittedAt.ToString("yyyy-MM-dd HH:mm");

                    if (app.KycStatus == "Pending")
                    {
                        divKycStepNode.Style["background"] = "var(--accent-warning)";
                        lblKycProgressBadge.InnerText = "Under Review";
                        lblKycProgressBadge.Attributes["class"] = "priority-badge priority-normal";
                    }
                    else if (app.KycStatus == "Approved")
                    {
                        divKycStepNode.Style["background"] = "var(--accent-success)";
                        lblKycProgressBadge.InnerText = "Approved";
                        lblKycProgressBadge.Attributes["class"] = "priority-badge";
                        lblKycProgressBadge.Style["color"] = "var(--accent-success)";
                        lblKycProgressBadge.Style["background"] = "rgba(16, 185, 129, 0.15)";
                        lblKycProgressBadge.Style["border"] = "1px solid rgba(16, 185, 129, 0.2)";
                    }
                    else if (app.KycStatus == "Rejected")
                    {
                        divKycStepNode.Style["background"] = "var(--accent-danger)";
                        lblKycProgressBadge.InnerText = "Rejected";
                        lblKycProgressBadge.Attributes["class"] = "priority-badge priority-high";
                    }

                    if (app.KycStatus != "Approved")
                    {
                        divAccStepNode.Style["background"] = "var(--text-muted)";
                        lblAccProgressBadge.InnerText = "Waiting for KYC";
                        lblAccProgressBadge.Attributes["class"] = "priority-badge priority-normal";
                    }
                    else if (app.AccountStatus == "Pending")
                    {
                        divAccStepNode.Style["background"] = "var(--accent-warning)";
                        lblAccProgressBadge.InnerText = "Under Review";
                        lblAccProgressBadge.Attributes["class"] = "priority-badge priority-normal";
                    }
                    else if (app.AccountStatus == "Approved")
                    {
                        divAccStepNode.Style["background"] = "var(--accent-success)";
                        lblAccProgressBadge.InnerText = "Approved";
                        lblAccProgressBadge.Attributes["class"] = "priority-badge";
                        lblAccProgressBadge.Style["color"] = "var(--accent-success)";
                        lblAccProgressBadge.Style["background"] = "rgba(16, 185, 129, 0.15)";
                        lblAccProgressBadge.Style["border"] = "1px solid rgba(16, 185, 129, 0.2)";
                    }
                    else if (app.AccountStatus == "Rejected")
                    {
                        divAccStepNode.Style["background"] = "var(--accent-danger)";
                        lblAccProgressBadge.InnerText = "Rejected";
                        lblAccProgressBadge.Attributes["class"] = "priority-badge priority-high";
                    }

                    litAppAccType.Text = app.RequestedAccountType + " Account";
                    litAppDeposit.Text = app.InitialDeposit.ToString("C") + " (" + app.Currency + ")";
                    litAppPAN.Text = MaskDocumentNumber(app.PanNumber);
                    litAppAadhaar.Text = MaskDocumentNumber(app.AadhaarNumber);

                    return;
                }
            }

            phPendingApplication.Visible = false;
            phNormalDashboard.Visible = true;

            // Fetch Current User Details to get LastLoginAt
            var userResponse = ApiClient.GetAsync<CurrentUserResponse>("auth/sessions/current", token).GetAwaiter().GetResult();
            if (userResponse.Success && userResponse.Data != null)
            {
                litLastLogin.Text = userResponse.Data.LastLoginAt?.ToString("yyyy-MM-dd HH:mm") ?? "First Access";
            }

            // Fetch Customer details to get name
            var custResponse = ApiClient.GetAsync<CustomerDto>($"customers/{customerId}", token).GetAwaiter().GetResult();
            if (custResponse.Success && custResponse.Data != null)
            {
                litCustomerName.Text = $"{custResponse.Data.FirstName} {custResponse.Data.LastName}";
            }

            // Fetch and bind Accounts list
            var accountsResponse = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accountsResponse.Success && accountsResponse.Data != null)
            {
                rptAccountsSummary.DataSource = accountsResponse.Data;
                rptAccountsSummary.DataBind();
            }

            // Fetch and bind Active Loans
            var loansResponse = ApiClient.GetAsync<List<LoanDto>>($"loans/history/customer/{customerId}", token).GetAwaiter().GetResult();
            if (loansResponse.Success && loansResponse.Data != null)
            {
                rptLoansSummary.DataSource = loansResponse.Data.Where(l => l.Status == "Active" || l.Status == "Approved").ToList();
                rptLoansSummary.DataBind();
            }
            else
            {
                rptLoansSummary.DataSource = null;
                rptLoansSummary.DataBind();
            }

            // Fetch and bind Active Fixed Deposits Summary
            var fdListResponse = ApiClient.GetAsync<List<FDDto>>($"fds/customer/{customerId}", token).GetAwaiter().GetResult();
            if (fdListResponse.Success && fdListResponse.Data != null)
            {
                rptFDsSummary.DataSource = fdListResponse.Data.Where(f => f.Status == "Active").ToList();
                rptFDsSummary.DataBind();
            }
            else
            {
                rptFDsSummary.DataSource = null;
                rptFDsSummary.DataBind();
            }

            // Fetch and bind Notifications list
            var notifResponse = ApiClient.GetAsync<List<NotificationDto>>("notifications", token).GetAwaiter().GetResult();
            if (notifResponse.Success && notifResponse.Data != null)
            {
                var unread = notifResponse.Data.Count(n => !n.IsRead);
                litUnreadCount.Text = unread.ToString();

                var preview = notifResponse.Data.Take(3).ToList();
                rptNotificationsPreview.DataSource = preview;
                rptNotificationsPreview.DataBind();
            }
            else
            {
                litUnreadCount.Text = "0";
                rptNotificationsPreview.DataSource = null;
                rptNotificationsPreview.DataBind();
            }

            // Fetch and bind Quick Beneficiaries list
            var benResponse = ApiClient.GetAsync<List<BeneficiaryDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();
            if (benResponse.Success && benResponse.Data != null)
            {
                litTotalPayees.Text = benResponse.Data.Count.ToString();
                litActivePayees.Text = benResponse.Data.Count(b => b.IsActive).ToString();
                // Find account details/numbers for Nicknames to display
                rptQuickBeneficiaries.DataSource = benResponse.Data.Take(4).ToList();
                rptQuickBeneficiaries.DataBind();
            }
            else
            {
                litTotalPayees.Text = "0";
                litActivePayees.Text = "0";
                rptQuickBeneficiaries.DataSource = null;
                rptQuickBeneficiaries.DataBind();
            }

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId))
            {
                if (accountsResponse.Success && accountsResponse.Data != null && accountsResponse.Data.Count > 0)
                {
                    activeId = accountsResponse.Data[0].AccountId.ToString();
                    Session["ActiveAccountId"] = activeId;
                }
                else
                {
                    // Wait for layout initialization to establish default active account context
                    return;
                }
            }

            // 1. DYNAMIC COMPONENT RENDERING GATES
            if (activeId.StartsWith("FD_"))
            {
                // FIXED DEPOSIT WORKSPACE MODE
                phFDView.Visible = true;
                phTransactionalView.Visible = false;

                int fdId = Convert.ToInt32(activeId.Substring(3));
                var fdResponse = ApiClient.GetAsync<FDDto>($"fds/{fdId}", token).GetAwaiter().GetResult();

                if (fdResponse.Success && fdResponse.Data != null)
                {
                    var fd = fdResponse.Data;
                    litFDPrincipal.Text = $"\u20B9{fd.PrincipalAmount:N2}";
                    litFDMaturityAmount.Text = $"\u20B9{fd.MaturityAmount:N2}";
                    litFDInterestRate.Text = $"{fd.InterestRate:N2}%";
                    litFDTenure.Text = $"{fd.TenureMonths} Months";
                    litFDMaturityDate.Text = fd.MaturityDate.ToString("yyyy-MM-dd");
                    litFDAutoRenewal.Text = fd.AutoRenewal ? "Enabled" : "Disabled";
                    litFDStatus.Text = fd.Status;

                    // Compute Maturity progress percentage
                    double totalSecs = (fd.MaturityDate - fd.CreatedAt).TotalSeconds;
                    double elapsedSecs = (DateTime.UtcNow - fd.CreatedAt).TotalSeconds;

                    double pct = 0;
                    if (totalSecs > 0)
                    {
                        pct = Math.Min(100, Math.Max(0, (elapsedSecs / totalSecs) * 100));
                    }

                    fdProgressFill.Style["width"] = $"{pct:F0}%";
                    litFDPercent.Text = $"{pct:F0}% Complete";
                }
                else
                {
                    ShowErrorMessage("Failed to load Fixed Deposit details: " + fdResponse.Message);
                }
            }
            else
            {
                // TRANSACTIONAL ACCOUNT WORKSPACE MODE (SAVINGS / CURRENT)
                phFDView.Visible = false;
                phTransactionalView.Visible = true;

                int accountId = Convert.ToInt32(activeId);
                var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();

                if (accResponse.Success && accResponse.Data != null)
                {
                    var acc = accResponse.Data;
                    litTransBalance.Text = $"\u20B9{acc.Balance:N2}";
                    litTransSub.Text = $"{acc.AccountType} Account | Number: {acc.AccountNumber} | Status: {acc.Status}";

                    // 1.1 DYNAMIC SAVINGS INTEREST GATES
                    if (acc.AccountType == "Savings")
                    {
                        phSavingsInterestPanel.Visible = true;
                        litSavingsRate.Text = $"{acc.InterestRate:N2}% APY";

                        // Calculate Est. Daily Interest: (Balance * (InterestRate / 100)) / 365
                        decimal dailyInterest = 0;
                        if (acc.InterestRate > 0)
                        {
                            dailyInterest = (acc.Balance * (acc.InterestRate / 100m)) / 365m;
                        }
                        litSavingsDaily.Text = $"\u20B9{dailyInterest:N4}";

                        // Query transaction history to sum up accrued interest
                        decimal totalAccrued = 0;
                        var historyResponse = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={accountId}", token).GetAwaiter().GetResult();
                        if (historyResponse.Success && historyResponse.Data != null)
                        {
                            totalAccrued = historyResponse.Data
                                .Where(t => t.TransactionType == "Deposit" && t.Remarks != null && t.Remarks.IndexOf("Interest", StringComparison.OrdinalIgnoreCase) >= 0)
                                .Sum(t => t.Amount);
                        }
                        litSavingsAccrued.Text = $"\u20B9{totalAccrued:N2}";
                    }
                    else
                    {
                        phSavingsInterestPanel.Visible = false;
                    }

                    // Fetch and bind Active Cards for the account
                    var cardsResponse = ApiClient.GetAsync<List<CardDto>>($"cards/account/{accountId}", token).GetAwaiter().GetResult();
                    if (cardsResponse.Success && cardsResponse.Data != null)
                    {
                        rptCardsSummary.DataSource = cardsResponse.Data;
                        rptCardsSummary.DataBind();
                    }
                    else
                    {
                        rptCardsSummary.DataSource = null;
                        rptCardsSummary.DataBind();
                    }

                    // Fetch and bind mini-ledger statement
                    var txnResponse = ApiClient.GetAsync<List<TransactionDto>>($"transactions/statement/mini/{accountId}", token).GetAwaiter().GetResult();
                    if (txnResponse.Success && txnResponse.Data != null)
                    {
                        // Bind top 5 recent transactions
                        var displayTxns = txnResponse.Data.Take(5).ToList();
                        gvRecentTransactions.DataSource = displayTxns;
                        gvRecentTransactions.DataBind();
                    }
                    else
                    {
                        gvRecentTransactions.DataSource = null;
                        gvRecentTransactions.DataBind();
                    }
                }
                else
                {
                    ShowErrorMessage("Failed to load Account details: " + accResponse.Message);
                }
            }
        }

        protected void btnQuickTransfer_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Fund transfers are prohibited on Fixed Deposit profiles.");
                return;
            }

            int fromAccountId = Convert.ToInt32(activeId);
            string toAccNum = txtQuickToAccount.Text.Trim();
            string amountStr = txtQuickAmount.Text.Trim();
            string remarks = txtQuickRemarks.Text.Trim();

            if (string.IsNullOrEmpty(toAccNum) || string.IsNullOrEmpty(amountStr))
            {
                ShowErrorMessage("Recipient Account Number and Amount are required.");
                return;
            }

            if (!decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid transfer amount greater than \u20B90.");
                return;
            }

            string token = Session["Token"].ToString();

            // 1. Limit safeguards based on account type
            var fromAccResponse = ApiClient.GetAsync<AccountDto>($"accounts/{fromAccountId}", token).GetAwaiter().GetResult();
            if (fromAccResponse.Success && fromAccResponse.Data != null)
            {
                var acc = fromAccResponse.Data;
                decimal limit = acc.AccountType == "Savings" ? 50000m : 500000m;
                if (amount > limit)
                {
                    ShowErrorMessage($"Transfer amount exceeds limit. The maximum single limit for {acc.AccountType} profiles is \u20B9{limit:N2}.");
                    return;
                }
            }

            // 2. Lookup recipient AccountId by AccountNumber
            var searchResponse = ApiClient.GetAsync<AccountDto>($"accounts/search?accountNumber={toAccNum}", token).GetAwaiter().GetResult();
            if (!searchResponse.Success || searchResponse.Data == null)
            {
                ShowErrorMessage("Recipient account was not found. Please verify the account number.");
                return;
            }

            int toAccountId = searchResponse.Data.AccountId;

            if (fromAccountId == toAccountId)
            {
                ShowErrorMessage("Cannot transfer funds to the same source account.");
                return;
            }

            // 3. Dispatch Transfer API request
            var payload = new
            {
                FromAccountId = fromAccountId,
                ToAccountId = toAccountId,
                Amount = amount,
                Remarks = string.IsNullOrEmpty(remarks) ? "P2P Quick Transfer" : remarks
            };

            var transferResponse = ApiClient.PostAsync<object, object>("transactions/transfer", payload, token).GetAwaiter().GetResult();

            if (transferResponse.Success)
            {
                ShowSuccessMessage($"Successfully transferred \u20B9{amount:N2} to Account: {toAccNum}.");
                txtQuickToAccount.Text = "";
                txtQuickAmount.Text = "";
                txtQuickRemarks.Text = "";
                LoadDashboardDetails();

                // Trigger sidebar/header refresh (balance change)
                Response.Redirect(Request.RawUrl);
            }
            else
            {
                ShowErrorMessage(transferResponse.Message ?? "P2P transfer request rejected by server.");
            }
        }

        protected void btnLiquidateFD_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || !activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Invalid operation context.");
                return;
            }

            int fdId = Convert.ToInt32(activeId.Substring(3));
            string token = Session["Token"].ToString();

            var closeResponse = ApiClient.PostAsync<object, object>($"fds/{fdId}/close", null, token).GetAwaiter().GetResult();

            if (closeResponse.Success)
            {
                // Switch session context back to primary standard checking/savings account
                Session["ActiveAccountId"] = null; // Forces recalculation in Master selector load

                // Redirect user to refresh dropdown lists
                Response.Redirect("~/Pages/Auth/Dashboard.aspx");
            }
            else
            {
                ShowErrorMessage(closeResponse.Message ?? "Fixed Deposit early termination request rejected.");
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

        protected void btnDownloadMini_Click(object sender, EventArgs e)
        {
            RequestAndDownloadStatement("Mini", "PDF");
        }

        protected void btnDownloadMonthly_Click(object sender, EventArgs e)
        {
            RequestAndDownloadStatement("Monthly", "Excel");
        }

        private void RequestAndDownloadStatement(string type, string format)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Statements can only be generated for transactional accounts.");
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();

            DateTime toDate = DateTime.UtcNow;
            DateTime fromDate = type == "Mini" ? toDate.AddDays(-7) : toDate.AddDays(-30);

            var payload = new
            {
                AccountId = accountId,
                FromDate = fromDate,
                ToDate = toDate,
                Format = format
            };

            var response = ApiClient.PostAsync<object, Newtonsoft.Json.Linq.JObject>("statements/request", payload, token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                string jsonString = response.Data.ToString(Newtonsoft.Json.Formatting.Indented);

                Response.Clear();
                Response.ContentType = "application/json";
                Response.AddHeader("content-disposition", $"attachment;filename=Statement_{accountId}_{type}.json");
                Response.Write(jsonString);
                Response.End();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to request statement from server.");
            }
        }

        public string GetTransactionStyle(object typeObj, object fromAccIdObj)
        {
            if (typeObj == null) return "color: var(--accent-success);";
            string type = typeObj.ToString();
            if (type == "Withdraw" || type == "Fee" || type == "Charge")
                return "color: var(--accent-danger);";

            if (type == "Transfer")
            {
                string activeId = Session["ActiveAccountId"]?.ToString();
                if (fromAccIdObj != null && activeId != null && fromAccIdObj.ToString() == activeId)
                {
                    return "color: var(--accent-danger);";
                }
            }
            return "color: var(--accent-success);";
        }

        public string GetTransactionSign(object typeObj, object fromAccIdObj)
        {
            if (typeObj == null) return "+";
            string type = typeObj.ToString();
            if (type == "Withdraw" || type == "Fee" || type == "Charge")
                return "-";

            if (type == "Transfer")
            {
                string activeId = Session["ActiveAccountId"]?.ToString();
                if (fromAccIdObj != null && activeId != null && fromAccIdObj.ToString() == activeId)
                {
                    return "-";
                }
            }
            return "+";
        }

        private string MaskDocumentNumber(string num)
        {
            if (string.IsNullOrEmpty(num)) return "N/A";
            if (num.Length <= 4) return num;
            return new string('x', num.Length - 4) + num.Substring(num.Length - 4);
        }

        protected void btnResubmitApplication_Click(object sender, EventArgs e)
        {
            pnlAppError.Visible = false;
            pnlAppSuccess.Visible = false;

            string pan = txtResubmitPan.Text.Trim();
            string aadhaar = txtResubmitAadhaar.Text.Trim();
            string dl = txtResubmitDL.Text.Trim();
            string passport = txtResubmitPassport.Text.Trim();

            if (string.IsNullOrEmpty(pan) || string.IsNullOrEmpty(aadhaar))
            {
                ShowAppError("PAN and Aadhaar numbers are required.");
                return;
            }

            if (pan.Length != 10)
            {
                ShowAppError("PAN Number must be exactly 10 characters long.");
                return;
            }

            if (aadhaar.Length != 12 || !aadhaar.All(char.IsDigit))
            {
                ShowAppError("Aadhaar Number must be exactly 12 digits.");
                return;
            }

            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            var payload = new
            {
                PanNumber = pan,
                AadhaarNumber = aadhaar,
                DrivingLicenceNumber = string.IsNullOrEmpty(dl) ? null : dl,
                PassportNumber = string.IsNullOrEmpty(passport) ? null : passport
            };

            var response = ApiClient.PostAsync<object, object>($"customers/{customerId}/application/resubmit", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowAppSuccess("Your application has been updated and resubmitted successfully.");
                LoadDashboardDetails();
            }
            else
            {
                ShowAppError(response.Message ?? "Failed to resubmit application.");
            }
        }

        private void ShowAppError(string msg)
        {
            pnlAppError.Visible = true;
            litAppErrorMsg.Text = HttpUtility.HtmlEncode(msg);
        }

        private void ShowAppSuccess(string msg)
        {
            pnlAppSuccess.Visible = true;
            litAppSuccessMsg.Text = HttpUtility.HtmlEncode(msg);
        }
    }

    public class AccountOpeningApplicationDto
    {
        public int ApplicationId { get; set; }
        public string ApplicationNumber { get; set; }
        public string RequestedAccountType { get; set; }
        public decimal InitialDeposit { get; set; }
        public string Currency { get; set; }
        public string KycStatus { get; set; }
        public string AccountStatus { get; set; }
        public string OverallStatus { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string KycRejectionReason { get; set; }
        public string AccountRejectionReason { get; set; }
        public string PanNumber { get; set; }
        public string AadhaarNumber { get; set; }
        public string DrivingLicenceNumber { get; set; }
        public string PassportNumber { get; set; }
    }
}