using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;
using banking_frontend.Auth;

namespace banking_frontend.Customer
{
    public partial class Accounts : System.Web.UI.Page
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
                ddlNewAccType.Items.Clear();
                ddlNewAccType.Items.Add(new ListItem("High-Yield Savings (4.00% APY)", "Savings"));
                ddlNewAccType.Items.Add(new ListItem("Checking Current Account", "Checking"));

                LoadAccountsList();
            }
        }

        private void LoadAccountsList()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string activeId = Session["ActiveAccountId"]?.ToString();

            // Fetch normal checking/savings
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            // Fetch Fixed Deposits
            var fdsRes = ApiClient.GetAsync<List<FDDto>>($"fds/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<AccountDisplayItem>();

            // Calculate Portfolio summaries & counters
            int totalAccounts = 0;
            int activeAccounts = 0;
            int savingsAccounts = 0;
            int currentAccounts = 0;

            decimal totalBalance = 0;
            decimal savingsBalance = 0;
            decimal currentBalance = 0;
            string primaryAccountNo = "N/A";
            string customerNameVal = "John Doe";

            // Fetch Customer details to get name
            var custResponse = ApiClient.GetAsync<CustomerDto>($"customers/{customerId}", token).GetAwaiter().GetResult();
            if (custResponse.Success && custResponse.Data != null)
            {
                customerNameVal = $"{custResponse.Data.FirstName} {custResponse.Data.LastName}";
            }

            if (accountsRes.Success && accountsRes.Data != null)
            {
                int index = 0;
                foreach (var acc in accountsRes.Data)
                {
                    string selectVal = acc.AccountId.ToString();
                    bool isPrimary = (index == 0); // Designate the first checking/current as primary
                    if (isPrimary)
                    {
                        primaryAccountNo = $"{acc.AccountNumber} ({acc.AccountType})";
                    }

                    totalAccounts++;
                    if (acc.Status == "Active") activeAccounts++;
                    if (acc.AccountType == "Savings")
                    {
                        savingsAccounts++;
                        savingsBalance += acc.Balance;
                    }
                    else
                    {
                        currentAccounts++;
                        currentBalance += acc.Balance;
                    }
                    totalBalance += acc.Balance;

                    DateTime opened = DateTime.Today.AddMonths(-6);

                    displayList.Add(new AccountDisplayItem
                    {
                        AccountId = acc.AccountId,
                        DisplayId = acc.AccountNumber,
                        DisplayType = acc.AccountType,
                        Balance = acc.Balance,
                        MinimumBalance = acc.MinimumBalance,
                        Rate = acc.AccountType == "Savings" ? 4.00m : 0.00m,
                        MaturityDate = null,
                        SelectValue = selectVal,
                        IsActiveContext = (selectVal == activeId),
                        IsPrimary = isPrimary,
                        Status = acc.Status,
                        OpenedDate = opened
                    });
                    index++;
                }
            }

            if (fdsRes.Success && fdsRes.Data != null)
            {
                foreach (var fd in fdsRes.Data)
                {
                    string selectVal = "FD_" + fd.FDId;
                    totalAccounts++;
                    if (fd.Status == "Active") activeAccounts++;

                    displayList.Add(new AccountDisplayItem
                    {
                        AccountId = fd.FDId,
                        DisplayId = "FD-" + fd.FDId,
                        DisplayType = "FD",
                        Balance = fd.PrincipalAmount,
                        MinimumBalance = 0.00m,
                        Rate = fd.InterestRate,
                        MaturityDate = fd.MaturityDate,
                        MaturityAmount = fd.MaturityAmount,
                        AutoRenewal = fd.AutoRenewal,
                        SelectValue = selectVal,
                        IsActiveContext = (selectVal == activeId),
                        IsPrimary = false,
                        Status = fd.Status,
                        OpenedDate = fd.CreatedAt
                    });
                }
            }

            // Fallback for default active account context if null
            if (string.IsNullOrEmpty(activeId) && displayList.Count > 0)
            {
                activeId = displayList[0].SelectValue;
                Session["ActiveAccountId"] = activeId;
                foreach (var item in displayList)
                {
                    if (item.SelectValue == activeId)
                    {
                        item.IsActiveContext = true;
                    }
                }
            }

            // Bind selectors
            rptAccounts.DataSource = displayList;
            rptAccounts.DataBind();

            // Set Header Counts
            litTotalAccountsCount.Text = $"{totalAccounts} Accounts";
            litActiveAccountsCount.Text = $"{activeAccounts} Active";
            litSavingsAccountsCount.Text = $"{savingsAccounts} Savings";
            litCurrentAccountsCount.Text = $"{currentAccounts} Current";

            // Set Portfolio Summary values
            litTotalBalance.Text = $"\u20B9{totalBalance:N2}";
            litSavingsBalance.Text = $"\u20B9{savingsBalance:N2}";
            litCurrentBalance.Text = $"\u20B9{currentBalance:N2}";
            litPrimaryAccount.Text = primaryAccountNo;

            var appRes = ApiClient.GetAsync<Newtonsoft.Json.Linq.JObject>($"customers/{customerId}/application", token).GetAwaiter().GetResult();
            if (appRes.Success && appRes.Data != null)
            {
                string overallStatus = appRes.Data["overallStatus"]?.ToString();
                if (totalAccounts > 0 && overallStatus == "UnderReview")
                {
                    pnlPendingRequestPill.Visible = true;
                    btnShowOpenAccountModal.Enabled = false;
                    btnShowOpenAccountModal.Text = "Request Pending";
                    btnShowOpenAccountModal.Style["opacity"] = "0.6";
                    btnShowOpenAccountModal.Style["cursor"] = "not-allowed";
                }
                else
                {
                    pnlPendingRequestPill.Visible = false;
                    btnShowOpenAccountModal.Enabled = true;
                    btnShowOpenAccountModal.Text = "Open New Account";
                    btnShowOpenAccountModal.Style["opacity"] = "1";
                    btnShowOpenAccountModal.Style["cursor"] = "pointer";
                }
            }

            // Bind the active account detail section (sections 4-9)
            BindActiveAccountDetails(activeId, displayList, customerNameVal);
        }

        private void BindActiveAccountDetails(string activeId, List<AccountDisplayItem> displayList, string customerName)
        {
            var selected = displayList.FirstOrDefault(x => x.SelectValue == activeId);
            if (selected == null)
            {
                phSelectedAccountDetails.Visible = false;
                return;
            }

            phSelectedAccountDetails.Visible = true;

            // Check session for custom nicknames
            var nicknames = Session["AccountNicknames"] as Dictionary<string, string>;
            if (nicknames == null)
            {
                nicknames = new Dictionary<string, string>();
                Session["AccountNicknames"] = nicknames;
            }
            string nicknameVal = nicknames.ContainsKey(activeId) ? nicknames[activeId] : (selected.DisplayType + " Account");
            txtRenameNickname.Text = nicknameVal;

            // Overview Section
            litSelAccNumber.Text = selected.DisplayId;
            litSelAccType.Text = selected.DisplayType;
            litSelCustNumber.Text = "CUS-" + Session["CustomerId"]?.ToString().PadLeft(5, '0');
            litSelHolder.Text = customerName;
            litSelBalance.Text = $"\u20B9{selected.Balance:N2}";
            litSelStatus.Text = selected.Status;
            litSelPrimary.Text = selected.IsPrimary ? "Primary" : "Secondary";
            litSelOpened.Text = selected.OpenedDate.ToString("dd MMM yyyy");

            // Financial Details Section
            litFinAvailable.Text = $"\u20B9{selected.Balance:N2}";
            litFinLedger.Text = $"\u20B9{selected.Balance:N2}";
            litFinMinBal.Text = selected.DisplayType == "FD" ? "N/A" : $"\u20B9{selected.MinimumBalance:N2}";
            litFinInterest.Text = $"{selected.Rate:N2}%";
            litFinEligible.Text = selected.DisplayType == "Savings" || selected.DisplayType == "FD" ? "Yes" : "No";
            litFinLimit.Text = selected.DisplayType == "FD" ? "N/A" : (selected.DisplayType == "Savings" ? "\u20B91,00,000.00" : "\u20B92,50,000.00");

            // Configuration Section
            litConfType.Text = selected.DisplayType;
            litConfCurrency.Text = "INR (\u20B9)";
            litConfPrimary.Text = selected.IsPrimary ? "Yes" : "No";
            litConfNickname.Text = nicknameVal;
            litConfCreated.Text = selected.OpenedDate.ToString("dd MMM yyyy");
            litConfUpdated.Text = "Today";

            // Rules & Limits Section
            litRuleMinBal.Text = selected.DisplayType == "FD" ? "N/A" : $"\u20B9{selected.MinimumBalance:N2}";
            litRuleLimit.Text = selected.DisplayType == "FD" ? "N/A" : (selected.DisplayType == "Savings" ? "\u20B91,00,000/day" : "\u20B92,50,000/day");
            litRuleWithdrawal.Text = selected.DisplayType == "FD" ? "Locked (Maturity only)" : "Allowed";
            litRuleDeposit.Text = selected.DisplayType == "FD" ? "Prohibited" : "Allowed";
            litRuleTransfers.Text = selected.DisplayType == "FD" ? "Prohibited" : "Allowed";
            litRuleInterest.Text = selected.DisplayType == "Savings" || selected.DisplayType == "FD" ? "Yes" : "No";

            // Account Status Section
            litStatStatus.Text = selected.Status;
            litStatFreeze.Text = selected.Status == "Frozen" ? "Yes" : "No";
            litStatTx.Text = selected.Status == "Active" ? "Allowed" : "Disabled";
            litStatHealth.Text = selected.Status == "Active" ? "Good Standing" : (selected.Status == "Frozen" ? "Administrative Hold (Frozen)" : "Terminated (Closed)");

            // Freeze button text and styling
            if (selected.Status == "Frozen")
            {
                btnRequestFreeze.Text = "Unfreeze Account";
                btnRequestFreeze.Enabled = true;
                btnRequestFreeze.Style["background"] = "rgba(16, 185, 129, 0.1)";
                btnRequestFreeze.Style["border"] = "1px solid rgba(16, 185, 129, 0.2)";
                btnRequestFreeze.Style["color"] = "var(--accent-success)";
                btnRequestFreeze.Style["cursor"] = "pointer";
                btnRequestFreeze.Style["opacity"] = "1";
            }
            else if (selected.Status == "Closed")
            {
                btnRequestFreeze.Text = "Account Closed";
                btnRequestFreeze.Enabled = false;
                btnRequestFreeze.Style["background"] = "rgba(255, 255, 255, 0.05)";
                btnRequestFreeze.Style["border"] = "1px solid var(--glass-border)";
                btnRequestFreeze.Style["color"] = "var(--text-muted)";
                btnRequestFreeze.Style["cursor"] = "not-allowed";
                btnRequestFreeze.Style["opacity"] = "0.5";
            }
            else
            {
                btnRequestFreeze.Text = "Freeze Account";
                btnRequestFreeze.Enabled = true;
                btnRequestFreeze.Style["background"] = "rgba(245, 158, 11, 0.1)";
                btnRequestFreeze.Style["border"] = "1px solid rgba(245, 158, 11, 0.2)";
                btnRequestFreeze.Style["color"] = "var(--accent-warning)";
                btnRequestFreeze.Style["cursor"] = "pointer";
                btnRequestFreeze.Style["opacity"] = "1";
            }

            // Close button text and styling
            if (selected.Status == "Closed")
            {
                btnCloseAccount.Text = "Account Closed";
                btnCloseAccount.Enabled = false;
                btnCloseAccount.Style["background"] = "rgba(255, 255, 255, 0.05)";
                btnCloseAccount.Style["border"] = "1px solid var(--glass-border)";
                btnCloseAccount.Style["color"] = "var(--text-muted)";
                btnCloseAccount.Style["cursor"] = "not-allowed";
                btnCloseAccount.Style["opacity"] = "0.5";
            }
            else if (selected.Status == "Frozen")
            {
                btnCloseAccount.Text = "Close Account";
                btnCloseAccount.Enabled = false;
                btnCloseAccount.Style["background"] = "rgba(239, 68, 68, 0.05)";
                btnCloseAccount.Style["border"] = "1px solid rgba(239, 68, 68, 0.1)";
                btnCloseAccount.Style["color"] = "var(--text-muted)";
                btnCloseAccount.Style["cursor"] = "not-allowed";
                btnCloseAccount.Style["opacity"] = "0.5";
            }
            else
            {
                btnCloseAccount.Text = "Close Account";
                btnCloseAccount.Enabled = true;
                btnCloseAccount.Style["background"] = "rgba(239, 68, 68, 0.1)";
                btnCloseAccount.Style["border"] = "1px solid rgba(239, 68, 68, 0.2)";
                btnCloseAccount.Style["color"] = "var(--accent-danger)";
                btnCloseAccount.Style["cursor"] = "pointer";
                btnCloseAccount.Style["opacity"] = "1";
            }

            // Quick Operations (Deposit / Withdraw) dynamic limits and validation
            bool isOperable = (selected.Status == "Active" && selected.DisplayType != "FD");
            btnExecuteDeposit.Enabled = isOperable;
            btnExecuteWithdraw.Enabled = isOperable;
            txtOpAmount.Enabled = isOperable;
            txtOpRemarks.Enabled = isOperable;
            btnExecuteDeposit.Style["opacity"] = isOperable ? "1" : "0.45";
            btnExecuteDeposit.Style["cursor"] = isOperable ? "pointer" : "not-allowed";
            btnExecuteWithdraw.Style["opacity"] = isOperable ? "1" : "0.45";
            btnExecuteWithdraw.Style["cursor"] = isOperable ? "pointer" : "not-allowed";

            if (selected.DisplayType == "Savings")
            {
                rvOpAmount.MaximumValue = "100000";
                rvOpAmount.ErrorMessage = "Amount must be between \u20B91 and \u20B91,00,000 for Savings account.";
                txtOpAmount.Attributes["placeholder"] = "e.g. 500 (Max \u20B91,00,000)";
            }
            else
            {
                rvOpAmount.MaximumValue = "250000";
                rvOpAmount.ErrorMessage = "Amount must be between \u20B91 and \u20B92,50,000 for Current account.";
                txtOpAmount.Attributes["placeholder"] = "e.g. 500 (Max \u20B92,50,000)";
            }

            lblDangerZoneError.Visible = false;
            lblDangerZoneError.Text = "";

            // Rename Nickname disabled when Closed
            btnRenameAccount.Enabled = (selected.Status != "Closed");
            txtRenameNickname.Enabled = (selected.Status != "Closed");
            btnRenameAccount.Style["opacity"] = (selected.Status != "Closed") ? "1" : "0.45";

            // Nominee registration button disabled when not Active
            btnOpenNomineeModal.Enabled = isOperable;
            btnOpenNomineeModal.Style["opacity"] = isOperable ? "1" : "0.45";
            btnOpenNomineeModal.Style["cursor"] = isOperable ? "pointer" : "not-allowed";

            // Load nominees for the current account context
            LoadNomineesList(activeId);
        }

        protected void rptAccounts_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "Activate")
            {
                string selectVal = e.CommandArgument.ToString();
                Session["ActiveAccountId"] = selectVal;
                Response.Redirect("~/Pages/Customer/Accounts.aspx");
            }
        }

        protected void btnRenameAccount_Click(object sender, EventArgs e)
        {
            Page.Validate("RenameAccGroup");
            if (!Page.IsValid) return;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (!string.IsNullOrEmpty(activeId))
            {
                var nicknames = Session["AccountNicknames"] as Dictionary<string, string>;
                if (nicknames == null)
                {
                    nicknames = new Dictionary<string, string>();
                    Session["AccountNicknames"] = nicknames;
                }
                nicknames[activeId] = txtRenameNickname.Text.Trim();
                ShowSuccessMessage("Nickname updated successfully!");
                LoadAccountsList();
            }
        }

        protected void btnDownloadDetails_Click(object sender, EventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId)) return;

            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            Response.Clear();
            Response.ContentType = "text/plain";
            Response.AddHeader("content-disposition", $"attachment;filename=account_details_{activeId}.txt");

            Response.Write("=========================================\n");
            Response.Write("       APEX TRUST - ACCOUNT DETAILS\n");
            Response.Write("=========================================\n");
            Response.Write($"Downloaded: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n");
            Response.Write($"Account ID / Ref: {activeId}\n");
            Response.Write($"Customer Ref: CUS-{customerId.ToString().PadLeft(5, '0')}\n");
            Response.End();
        }

        protected void btnDownloadAccStatement_Click(object sender, EventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Please select a standard Savings or Checking account to download statement.");
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"]?.ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            // Get account details
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == accountId);
            string accNumber = acc?.AccountNumber ?? activeId;
            decimal currentBal = acc?.Balance ?? 0;

            // Fetch transaction history
            var historyRes = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={accountId}", token).GetAwaiter().GetResult();
            var list = historyRes.Data ?? new List<TransactionDto>();

            // Sort ascending by Date to calculate running balances accurately
            var sortedTxns = list.OrderBy(t => t.CreatedAt).ToList();
            var displayList = new List<TransactionDisplayItem>();
            decimal running = currentBal;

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
                    RunningBalance = running
                });

                if (isCredit)
                    running -= t.Amount;
                else
                    running += t.Amount;
            }
            displayList.Reverse();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Date & Time,Transaction Reference,Type,Remarks,Debit (₹),Credit (₹),Running Balance (₹),Status");

            foreach (var item in displayList)
            {
                string debit = !item.IsCredit ? item.Amount.ToString("F2") : "";
                string credit = item.IsCredit ? item.Amount.ToString("F2") : "";
                string cleanRemarks = (item.Remarks ?? "").Replace("\"", "\"\"");
                sb.AppendLine($"\"{item.CreatedAt:yyyy-MM-dd HH:mm:ss}\",\"{item.TransactionNumber}\",\"{item.TransactionType}\",\"{cleanRemarks}\",\"{debit}\",\"{credit}\",\"{item.RunningBalance:F2}\",\"{item.Status}\"");
            }

            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.AddHeader("content-disposition", $"attachment;filename=Statement_{accNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            Response.ContentEncoding = System.Text.Encoding.UTF8;
            Response.BinaryWrite(System.Text.Encoding.UTF8.GetPreamble());
            Response.Write(sb.ToString());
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

        protected void btnRequestFreeze_Click(object sender, EventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Freeze operation is only available for checking and savings accounts.");
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == accountId);
            if (acc == null)
            {
                ShowErrorMessage("Account not found.");
                return;
            }

            if (acc.Status == "Closed")
            {
                ShowErrorMessage("Closed accounts cannot be frozen or modified.");
                return;
            }

            string newStatus = (acc.Status == "Frozen") ? "Active" : "Frozen";
            var payload = new { Status = newStatus };
            var response = ApiClient.PutAsync<object, object>($"accounts/{accountId}/status", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(newStatus == "Frozen" ? "Account successfully frozen. All operations and transactions on this account are now disabled." : "Account successfully unfrozen. Operations have been restored.");
                LoadAccountsList();
                updAccountsWorkspace.Update();
            }
            else
            {
                ShowErrorMessage("Failed to update account status: " + response.Message);
            }
        }

        protected void btnCloseAccount_Click(object sender, EventArgs e)
        {
            lblDangerZoneError.Visible = false;
            lblDangerZoneError.Text = "";

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                lblDangerZoneError.Text = "Closure is only available for checking and savings accounts.";
                lblDangerZoneError.Visible = true;
                ShowErrorMessage("Closure is only available for checking and savings accounts.");
                updAccountsWorkspace.Update();
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == accountId);
            if (acc == null)
            {
                lblDangerZoneError.Text = "Account not found.";
                lblDangerZoneError.Visible = true;
                ShowErrorMessage("Account not found.");
                updAccountsWorkspace.Update();
                return;
            }

            if (acc.Status == "Closed")
            {
                lblDangerZoneError.Text = "This account is already closed.";
                lblDangerZoneError.Visible = true;
                ShowErrorMessage("This account is already closed.");
                updAccountsWorkspace.Update();
                return;
            }

            if (acc.Balance > 0)
            {
                lblDangerZoneError.Text = $"Account cannot be closed while its balance is \u20B9{acc.Balance:N2}. Please withdraw or transfer all funds out first.";
                lblDangerZoneError.Visible = true;
                ShowErrorMessage($"Account cannot be closed while its balance is \u20B9{acc.Balance:N2}. Please withdraw or transfer all funds out first.");
                updAccountsWorkspace.Update();
                return;
            }

            var payload = new { Status = "Closed" };
            var response = ApiClient.PutAsync<object, object>($"accounts/{accountId}/status", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                lblDangerZoneError.Visible = false;
                lblDangerZoneError.Text = "";
                ShowSuccessMessage("Account successfully closed. All activities and operations for this account have been permanently disabled.");
                LoadAccountsList();
                updAccountsWorkspace.Update();
            }
            else
            {
                lblDangerZoneError.Text = response.Message ?? "Failed to close account.";
                lblDangerZoneError.Visible = true;
                ShowErrorMessage("Failed to close account: " + response.Message);
                updAccountsWorkspace.Update();
            }
        }

        protected void btnOpenNewAccount_Click(object sender, EventArgs e)
        {
            lblNewAccDepositError.Visible = false;
            lblNewAccDepositError.Text = "";

            Page.Validate("OpenAccGroup");
            if (!Page.IsValid)
            {
                updOpenAccountModal.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string type = ddlNewAccType.SelectedValue;
            string depositStr = txtNewAccDeposit.Text.Trim();

            if (string.IsNullOrEmpty(depositStr))
            {
                lblNewAccDepositError.Text = "Initial deposit amount is required.";
                lblNewAccDepositError.Visible = true;
                updOpenAccountModal.Update();
                return;
            }

            if (!decimal.TryParse(depositStr, out decimal deposit) || deposit <= 0)
            {
                lblNewAccDepositError.Text = "Initial deposit must be a valid positive number.";
                lblNewAccDepositError.Visible = true;
                updOpenAccountModal.Update();
                return;
            }

            decimal minRequired = (type == "Savings") ? 100.00m : 500.00m;
            if (deposit < minRequired)
            {
                lblNewAccDepositError.Text = $"The minimum initial deposit to open a {type} account is \u20B9{minRequired:N2}.";
                lblNewAccDepositError.Visible = true;
                updOpenAccountModal.Update();
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                CustomerId = customerId,
                AccountType = type,
                InitialDeposit = deposit
            };

            var response = ApiClient.PostAsync<object, object>("accounts/request-open", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Your request to open a new account has been successfully submitted to the admin for approval.");
                txtNewAccDeposit.Text = "";
                lblNewAccDepositError.Visible = false;
                lblNewAccDepositError.Text = "";
                ScriptManager.RegisterStartupScript(this, GetType(), "CloseOpenAccountModalScript", "closeNewAccountModal();", true);
                LoadAccountsList();
                updAccountsWorkspace.Update();
                updOpenAccountModal.Update();
            }
            else
            {
                lblNewAccDepositError.Text = response.Message ?? "Failed to submit account request.";
                lblNewAccDepositError.Visible = true;
                updOpenAccountModal.Update();
            }
        }

        protected void btnExecuteDeposit_Click(object sender, EventArgs e)
        {
            Page.Validate("QuickOpGroup");
            if (!Page.IsValid)
            {
                updAccountsWorkspace.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId))
            {
                ShowErrorMessage("No active account context selected.");
                return;
            }

            if (activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Depositing funds is not allowed on Fixed Deposit accounts.");
                return;
            }

            string amountStr = txtOpAmount.Text.Trim();
            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid positive deposit amount.");
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();
            int customerId = Convert.ToInt32(Session["CustomerId"]);

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var selected = accountsRes.Data?.FirstOrDefault(x => x.AccountId == accountId);
            if (selected == null)
            {
                ShowErrorMessage("Selected account was not found.");
                return;
            }

            if (selected.Status != "Active")
            {
                ShowErrorMessage($"Deposit blocked. Account status is {selected.Status}.");
                return;
            }

            decimal maxDeposit = (selected.AccountType == "Savings") ? 100000m : 250000m;
            if (amount > maxDeposit)
            {
                ShowErrorMessage($"Deposit amount cannot exceed \u20B9{maxDeposit:N2} for {selected.AccountType} account.");
                updAccountsWorkspace.Update();
                return;
            }

            string remarks = string.IsNullOrEmpty(txtOpRemarks.Text) ? "Deposit Simulation" : txtOpRemarks.Text.Trim();

            var payload = new
            {
                AccountId = accountId,
                Amount = amount,
                Remarks = remarks
            };

            var response = ApiClient.PostAsync<object, TransactionApiResult>("transactions/deposit", payload, token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                ShowSuccessMessage($"Successfully deposited \u20B9{amount:N2}! Ref: {response.Data.TransactionNumber}. New Balance: \u20B9{response.Data.NewBalance:N2}");
                txtOpAmount.Text = "";
                txtOpRemarks.Text = "";
                LoadAccountsList();
                updAccountsWorkspace.Update();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Deposit simulation failed.");
            }
        }

        protected void btnExecuteWithdraw_Click(object sender, EventArgs e)
        {
            Page.Validate("QuickOpGroup");
            if (!Page.IsValid)
            {
                updAccountsWorkspace.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId))
            {
                ShowErrorMessage("No active account context selected.");
                return;
            }

            if (activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Withdrawing funds is not allowed on Fixed Deposit accounts.");
                return;
            }

            string amountStr = txtOpAmount.Text.Trim();
            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid positive withdrawal amount.");
                return;
            }

            int accountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();
            string remarks = string.IsNullOrEmpty(txtOpRemarks.Text) ? "Withdrawal Simulation" : txtOpRemarks.Text.Trim();

            // Enforce constraints
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (!accountsRes.Success || accountsRes.Data == null)
            {
                ShowErrorMessage("Failed to retrieve account details for verification.");
                return;
            }

            var selected = accountsRes.Data.FirstOrDefault(x => x.AccountId == accountId);
            if (selected == null)
            {
                ShowErrorMessage("Selected account was not found.");
                return;
            }

            if (selected.Status != "Active")
            {
                ShowErrorMessage($"Withdrawal blocked. Account status is {selected.Status}.");
                return;
            }

            decimal maxWithdraw = (selected.AccountType == "Savings") ? 100000m : 250000m;
            if (amount > maxWithdraw)
            {
                ShowErrorMessage($"Withdrawal amount cannot exceed \u20B9{maxWithdraw:N2} for {selected.AccountType} account.");
                updAccountsWorkspace.Update();
                return;
            }

            if (selected.Balance < amount)
            {
                ShowErrorMessage($"Insufficient funds. Available balance: \u20B9{selected.Balance:N2}");
                return;
            }

            if (selected.Balance - amount < selected.MinimumBalance)
            {
                ShowErrorMessage($"Withdrawal rejected. The operation would drop the balance below the required minimum balance of \u20B9{selected.MinimumBalance:N2}.");
                return;
            }

            // Daily Limit verification: Savings limit = \u20B95,000, Checking limit = \u20B910,000
            decimal dailyLimit = (selected.AccountType == "Savings") ? 5000.00m : 10000.00m;
            decimal withdrawnToday = 0.00m;
            var historyRes = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={accountId}", token).GetAwaiter().GetResult();
            if (historyRes.Success && historyRes.Data != null)
            {
                withdrawnToday = historyRes.Data
                    .Where(t => t.TransactionType == "Withdraw" && t.Status == "Success" && t.CreatedAt.Date == DateTime.Today)
                    .Sum(t => t.Amount);
            }
            if (withdrawnToday + amount > dailyLimit)
            {
                ShowErrorMessage($"Daily withdrawal limit exceeded. Daily limit is \u20B9{dailyLimit:N2}. You have already withdrawn \u20B9{withdrawnToday:N2} today.");
                return;
            }

            var payload = new
            {
                AccountId = accountId,
                Amount = amount,
                Remarks = remarks
            };

            var response = ApiClient.PostAsync<object, TransactionApiResult>("transactions/withdraw", payload, token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                ShowSuccessMessage($"Successfully withdrew \u20B9{amount:N2}! Ref: {response.Data.TransactionNumber}. New Balance: \u20B9{response.Data.NewBalance:N2}");
                txtOpAmount.Text = "";
                txtOpRemarks.Text = "";
                LoadAccountsList();
                updAccountsWorkspace.Update();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Withdrawal simulation failed.");
            }
        }

        protected void btnViewLedger_Click(object sender, EventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (!string.IsNullOrEmpty(activeId))
            {
                Response.Redirect("~/Pages/Customer/AccountDetails.aspx?accountId=" + activeId);
            }
            else
            {
                Response.Redirect("~/Pages/Customer/AccountDetails.aspx");
            }
        }

        public class TransactionApiResult
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public string TransactionNumber { get; set; }
            public decimal NewBalance { get; set; }
        }

        private void PopulateRelations()
        {
            ddlNomRelation.Items.Clear();
            ddlNomRelation.Items.Add(new ListItem("Spouse", "Spouse"));
            ddlNomRelation.Items.Add(new ListItem("Child", "Child"));
            ddlNomRelation.Items.Add(new ListItem("Parent", "Parent"));
            ddlNomRelation.Items.Add(new ListItem("Sibling", "Sibling"));
            ddlNomRelation.Items.Add(new ListItem("Other", "Other"));
        }

        private void LoadNomineesList(string activeId)
        {
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                rptNominees.Visible = false;
                pnlNoNominees.Visible = false;
                btnOpenNomineeModal.Visible = false;
                return;
            }

            rptNominees.Visible = true;
            btnOpenNomineeModal.Visible = true;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int currentAccountId = Convert.ToInt32(activeId);

            var response = ApiClient.GetAsync<List<NomineeDto>>($"customers/{customerId}/nominees", token).GetAwaiter().GetResult();

            var displayList = new List<NomineeDisplayItem>();
            bool hasNominees = false;

            if (response.Success && response.Data != null)
            {
                var filtered = response.Data.Where(n => n.AccountId == currentAccountId).ToList();
                if (filtered.Count > 0)
                {
                    hasNominees = true;
                    foreach (var n in filtered)
                    {
                        displayList.Add(new NomineeDisplayItem
                        {
                            NomineeId = n.NomineeId,
                            NomineeName = n.NomineeName,
                            Relationship = n.Relationship ?? "Other",
                            IsPrimary = n.IsPrimary,
                            AccountId = n.AccountId
                        });
                    }
                }
            }

            rptNominees.DataSource = displayList;
            rptNominees.DataBind();

            pnlNoNominees.Visible = !hasNominees;
        }

        protected void btnOpenNomineeModal_Click(object sender, EventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Please select a checking or savings account before registering a nominee.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int accountId = Convert.ToInt32(activeId);

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == accountId);
            if (acc == null || acc.Status != "Active")
            {
                ShowErrorMessage($"Nominees cannot be registered. Account status is {(acc != null ? acc.Status : "Inactive")}.");
                return;
            }

            pnlNomineeModal.Visible = true;
            txtNomineeName.Text = "";
            chkPrimaryNominee.Checked = false;
            PopulateRelations();
            updAccountsWorkspace.Update();
        }

        protected void btnCloseNomineeModal_Click(object sender, EventArgs e)
        {
            pnlNomineeModal.Visible = false;
            updAccountsWorkspace.Update();
        }

        protected void btnSubmitNominee_Click(object sender, EventArgs e)
        {
            Page.Validate("NomineeGroup");
            if (!Page.IsValid)
            {
                updAccountsWorkspace.Update();
                return;
            }

            string name = txtNomineeName.Text.Trim();
            string relation = ddlNomRelation.SelectedValue;
            bool isPrimary = chkPrimaryNominee.Checked;
            string activeId = Session["ActiveAccountId"]?.ToString();

            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Please select a checking or savings account before registering a nominee.");
                pnlNomineeModal.Visible = false;
                updAccountsWorkspace.Update();
                return;
            }

            int currentAccountId = Convert.ToInt32(activeId);
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == currentAccountId);
            if (acc == null || acc.Status != "Active")
            {
                ShowErrorMessage($"Nominees cannot be registered. Account status is {(acc != null ? acc.Status : "Inactive")}.");
                pnlNomineeModal.Visible = false;
                updAccountsWorkspace.Update();
                return;
            }

            if (string.IsNullOrEmpty(name))
            {
                ShowErrorMessage("Nominee legal name is required.");
                updAccountsWorkspace.Update();
                return;
            }

            // 1. Enforce max 2 nominees per account
            var listRes = ApiClient.GetAsync<List<NomineeDto>>($"customers/{customerId}/nominees", token).GetAwaiter().GetResult();
            if (listRes.Success && listRes.Data != null)
            {
                var existingCount = listRes.Data.Count(n => n.AccountId == currentAccountId);
                if (existingCount >= 2)
                {
                    ShowErrorMessage("An account can only have up to two nominees. No more than two nominees can be assigned per account.");
                    pnlNomineeModal.Visible = false;
                    updAccountsWorkspace.Update();
                    return;
                }
            }

            // 2. Submit Nominee
            var payload = new
            {
                NomineeName = name,
                Relationship = relation,
                IsPrimary = isPrimary,
                AccountId = currentAccountId
            };

            var response = ApiClient.PostAsync<object, object>($"customers/{customerId}/nominees", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Nominee successfully registered to this account.");
                pnlNomineeModal.Visible = false;

                // Refresh active details & list
                LoadAccountsList();
                updAccountsWorkspace.Update();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to add nominee details.");
                updAccountsWorkspace.Update();
            }
        }

        protected void rptNominees_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int currentAccountId = Convert.ToInt32(activeId);

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var acc = accountsRes.Data?.FirstOrDefault(x => x.AccountId == currentAccountId);
            if (acc == null || acc.Status != "Active")
            {
                ShowErrorMessage($"Nominee modifications are disabled. Account status is {(acc != null ? acc.Status : "Inactive")}.");
                return;
            }

            int nomineeId = Convert.ToInt32(e.CommandArgument);

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            if (e.CommandName == "DeleteNominee")
            {
                var response = ApiClient.DeleteAsync<object>($"customers/{customerId}/nominee/{nomineeId}", token).GetAwaiter().GetResult();
                if (response.Success)
                {
                    ShowSuccessMessage("Nominee successfully removed from this account.");
                    LoadAccountsList();
                }
                else
                {
                    ShowErrorMessage(response.Message ?? "Failed to remove nominee.");
                }
            }
            else if (e.CommandName == "SetPrimary")
            {
                var response = ApiClient.PutAsync<object, object>($"customers/{customerId}/nominee/{nomineeId}/primary", null, token).GetAwaiter().GetResult();
                if (response.Success)
                {
                    ShowSuccessMessage("Primary Nominee successfully updated for this account.");
                    LoadAccountsList();
                }
                else
                {
                    ShowErrorMessage(response.Message ?? "Failed to update primary status.");
                }
            }
        }

        private void ShowErrorMessage(string msg)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(msg);
            pnlSuccess.Visible = false;
            updAccountsWorkspace.Update();
        }

        private void ShowSuccessMessage(string msg)
        {
            pnlSuccess.Visible = true;
            litSuccessMsg.Text = HttpUtility.HtmlEncode(msg);
            pnlError.Visible = false;
            updAccountsWorkspace.Update();
        }

        protected void btnShowOpenAccountModal_Click(object sender, EventArgs e)
        {
            txtNewAccDeposit.Text = "";
            lblNewAccDepositError.Visible = false;
            lblNewAccDepositError.Text = "";
            updOpenAccountModal.Update();
        }

        protected void btnCancelOpenAccount_Click(object sender, EventArgs e)
        {
            txtNewAccDeposit.Text = "";
            lblNewAccDepositError.Visible = false;
            lblNewAccDepositError.Text = "";
            updOpenAccountModal.Update();
        }


    }

    public class AccountDisplayItem
    {
        public int AccountId { get; set; }
        public string DisplayId { get; set; }
        public string DisplayType { get; set; }
        public decimal Balance { get; set; }
        public decimal MinimumBalance { get; set; }
        public decimal Rate { get; set; }
        public DateTime? MaturityDate { get; set; }
        public decimal MaturityAmount { get; set; }
        public bool AutoRenewal { get; set; }
        public string Status { get; set; }
        public string SelectValue { get; set; }
        public bool IsActiveContext { get; set; }
        public bool IsPrimary { get; set; }
        public DateTime OpenedDate { get; set; }
    }

    public class NomineeDto
    {
        public int NomineeId { get; set; }
        public string NomineeName { get; set; }
        public string Relationship { get; set; }
        public bool IsPrimary { get; set; }
        public int? AccountId { get; set; }
    }

    public class NomineeDisplayItem
    {
        public int NomineeId { get; set; }
        public string NomineeName { get; set; }
        public string Relationship { get; set; }
        public bool IsPrimary { get; set; }
        public int? AccountId { get; set; }
    }
}