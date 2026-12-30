using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;
using banking_frontend.Customer;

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
            DownloadDashboardStatement("Mini");
        }

        protected void btnDownloadMonthly_Click(object sender, EventArgs e)
        {
            DownloadDashboardStatement("Monthly");
        }

        private void DownloadDashboardStatement(string type)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string token = Session["Token"]?.ToString();
            if (string.IsNullOrEmpty(token)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string activeId = Session["ActiveAccountId"]?.ToString();

            // Default to first transactional account if none selected
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                var listResponse = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                if (listResponse.Success && listResponse.Data != null && listResponse.Data.Count > 0)
                {
                    var firstAcc = listResponse.Data.FirstOrDefault(a => a.AccountType != "Fixed Deposit") ?? listResponse.Data[0];
                    activeId = firstAcc.AccountId.ToString();
                    Session["ActiveAccountId"] = activeId;
                }
                else
                {
                    ShowErrorMessage("No transactional bank accounts found to generate statements.");
                    return;
                }
            }

            int accountId = Convert.ToInt32(activeId);
            var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();
            if (!accResponse.Success || accResponse.Data == null)
            {
                ShowErrorMessage("Failed to retrieve account details for statement download.");
                return;
            }

            var acc = accResponse.Data;

            // Fetch transaction history
            var txnResponse = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={accountId}", token).GetAwaiter().GetResult();
            var rawList = txnResponse.Data ?? new List<TransactionDto>();

            var sortedTxns = rawList.OrderBy(t => t.CreatedAt).ToList();
            decimal currentRunning = acc.Balance;
            var displayList = new List<TransactionDisplayItem>();

            for (int i = sortedTxns.Count - 1; i >= 0; i--)
            {
                var t = sortedTxns[i];
                bool isCredit = t.TransactionType == "Deposit" || t.TransactionType == "Interest" ||
                                (t.TransactionType == "Transfer" && t.ToAccountId == accountId);

                displayList.Add(new TransactionDisplayItem
                {
                    TransactionId = t.TransactionId,
                    TransactionNumber = t.TransactionNumber,
                    TransactionType = t.TransactionType,
                    Amount = t.Amount,
                    Status = t.Status,
                    Remarks = t.Remarks,
                    CreatedAt = t.CreatedAt,
                    IsCredit = isCredit,
                    RunningBalance = currentRunning
                });

                if (isCredit)
                    currentRunning -= t.Amount;
                else
                    currentRunning += t.Amount;
            }
            displayList.Reverse(); // Newest first

            if (type == "Mini")
            {
                // Last 7 days in Text (.txt) format
                DateTime cutoff = DateTime.Now.Date.AddDays(-7);
                var filtered = displayList.Where(t => t.CreatedAt >= cutoff).ToList();

                string filename = $"MiniStatement_{acc.AccountNumber}_{DateTime.Now:yyyyMMdd}.txt";
                string output = "========================================================================\n" +
                                "                 APEX BANKING MINI STATEMENT                            \n" +
                                "========================================================================\n" +
                                $"Account Number : {acc.AccountNumber}\n" +
                                $"Account Type   : {acc.AccountType}\n" +
                                $"Current Balance: Rs.{acc.Balance:N2}\n" +
                                $"Report Scope   : Last 7 Days\n" +
                                $"Total Records  : {filtered.Count}\n" +
                                $"Generated Date : {DateTime.Now:dd MMM yyyy HH:mm}\n" +
                                "------------------------------------------------------------------------\n" +
                                "Date & Time       Code         Type      Description    Amount       Balance\n" +
                                "------------------------------------------------------------------------\n";
                if (filtered.Count == 0)
                {
                    output += "No transactions found in the last 7 days.\n";
                }
                else
                {
                    foreach (var item in filtered)
                    {
                        string sign = item.IsCredit ? "+" : "-";
                        string rem = (item.Remarks ?? "").Length > 14 ? (item.Remarks ?? "").Substring(0, 11) + "..." : (item.Remarks ?? "");
                        output += $"{item.CreatedAt:yyyy-MM-dd HH:mm}  {item.TransactionNumber.PadRight(12)} {item.TransactionType.PadRight(9)} {rem.PadRight(14)} {sign}Rs.{item.Amount:F2}   Rs.{item.RunningBalance:F2}\n";
                    }
                }
                output += "========================================================================\n" +
                          "End of Statement. Thank you for banking with Apex Bank.\n" +
                          "========================================================================\n";

                SendFileToClient("text/plain; charset=utf-8", filename, output);
            }
            else // Monthly: Current month starting from day one of this month in CSV (.csv) format
            {
                DateTime firstDayOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var filtered = displayList.Where(t => t.CreatedAt >= firstDayOfMonth).ToList();

                string filename = $"MonthlyLedger_{acc.AccountNumber}_{DateTime.Now:yyyyMM}.csv";
                string output = "Date & Time,Transaction Code,Type,Remarks,Debit,Credit,Running Balance,Status\n";
                foreach (var item in filtered)
                {
                    string debitVal = !item.IsCredit ? $"Rs.{item.Amount:F2}" : "";
                    string creditVal = item.IsCredit ? $"Rs.{item.Amount:F2}" : "";
                    string cleanRemarks = (item.Remarks ?? "").Replace("\"", "\"\"");
                    output += $"{item.CreatedAt:yyyy-MM-dd HH:mm},{item.TransactionNumber},{item.TransactionType},\"{cleanRemarks}\",{debitVal},{creditVal},Rs.{item.RunningBalance:F2},{item.Status}\n";
                }

                SendFileToClient("text/csv; charset=utf-8", filename, output);
            }
        }

        private void SendFileToClient(string contentType, string filename, string content)
        {
            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Buffer = true;
            Response.ContentType = contentType;
            Response.AddHeader("content-disposition", $"attachment;filename={filename}");
            Response.Write(content);
            Response.Flush();
            Response.SuppressContent = true;
            try
            {
                Response.End();
            }
            catch (System.Threading.ThreadAbortException)
            {
                // Expected when Response.End() stops execution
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