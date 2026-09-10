using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class AccountDetails : System.Web.UI.Page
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
                // Default: no date range constraints at start to show full ledger
                txtFromDate.Text = "";
                txtToDate.Text = "";
                txtMinAmount.Text = "";
                txtMaxAmount.Text = "";
                txtSearchRef.Text = "";

                // Populate custom dropdown options programmatically
                ddlFilterType.Items.Clear();
                ddlFilterType.Items.Add(new ListItem("All Transactions", "All"));
                ddlFilterType.Items.Add(new ListItem("Deposits Only", "Deposit"));
                ddlFilterType.Items.Add(new ListItem("Withdrawals Only", "Withdrawal"));
                ddlFilterType.Items.Add(new ListItem("Transfers In", "Transfer In"));
                ddlFilterType.Items.Add(new ListItem("Transfers Out", "Transfer Out"));
                ddlFilterType.Items.Add(new ListItem("Interest Credits", "Interest Credit"));
                ddlFilterType.Items.Add(new ListItem("Fees", "Fee"));
                ddlFilterType.Items.Add(new ListItem("Charges", "Charge"));
                ddlFilterType.Items.Add(new ListItem("Reversals", "Reversal"));

                ddlExportScope.Items.Clear();
                ddlExportScope.Items.Add(new ListItem("Mini Statement (Last 7 Days)", "Mini"));
                ddlExportScope.Items.Add(new ListItem("Monthly Statement (Last 30 Days)", "Monthly"));
                ddlExportScope.Items.Add(new ListItem("Custom Scope (Using Filters)", "Custom"));

                ddlExportFormat.Items.Clear();
                ddlExportFormat.Items.Add(new ListItem("Portable Document (PDF Text)", "PDF"));
                ddlExportFormat.Items.Add(new ListItem("Comma Separated Values (CSV)", "CSV"));
                ddlExportFormat.Items.Add(new ListItem("Structured Data (JSON)", "JSON"));

                LoadAccountDetails();
            }
        }

        private void LoadAccountDetails()
        {
            pnlError.Visible = false;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string activeId = Session["ActiveAccountId"]?.ToString();

            // Default to first savings/checking account if none selected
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
                    ShowErrorMessage("No active accounts found to load transaction history ledger.");
                    return;
                }
            }

            int accountId = Convert.ToInt32(activeId);

            // 1. Fetch Account Context info
            var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();
            if (accResponse.Success && accResponse.Data != null)
            {
                var acc = accResponse.Data;
                litAccNumber.Text = acc.AccountNumber;
                litAccType.Text = $"{acc.AccountType} Account";
                litAccBalance.Text = $"\u20B9{acc.Balance:N2}";
                litAccStatus.Text = acc.Status;

                // 2. Fetch full transactions history
                string filterType = ddlFilterType.SelectedValue;
                string fromDateStr = txtFromDate.Text;
                string toDateStr = txtToDate.Text;

                string url = $"transactions/history?accountId={accountId}";
                if (!string.IsNullOrEmpty(filterType) && filterType != "All")
                {
                    // Map visual type categories to endpoint filter codes if necessary
                    if (filterType == "Deposit") url += "&type=Deposit";
                    else if (filterType == "Withdrawal") url += "&type=Withdraw";
                    else if (filterType == "Transfer") url += "&type=Transfer";
                }
                if (DateTime.TryParse(fromDateStr, out DateTime fromDate))
                {
                    url += $"&fromDate={fromDate:yyyy-MM-dd}";
                }
                if (DateTime.TryParse(toDateStr, out DateTime toDate))
                {
                    url += $"&toDate={toDate:yyyy-MM-dd}";
                }

                var txnResponse = ApiClient.GetAsync<List<TransactionDto>>(url, token).GetAwaiter().GetResult();
                var rawList = txnResponse.Data ?? new List<TransactionDto>();

                // 3. Reverse-calculate running balances ascendingly from current balance
                var sortedTxns = rawList.OrderBy(t => t.CreatedAt).ToList();
                decimal currentRunning = acc.Balance;
                var computedList = new List<TransactionDisplayItem>();

                for (int i = sortedTxns.Count - 1; i >= 0; i--)
                {
                    var t = sortedTxns[i];
                    bool isCredit = t.TransactionType == "Deposit" || t.TransactionType == "Interest" ||
                                    (t.TransactionType == "Transfer" && t.ToAccountId == accountId);

                    computedList.Add(new TransactionDisplayItem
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

                computedList.Reverse(); // Return to newest first order

                // 4. In-Memory server side filtering for amount and reference/ID queries
                var filteredList = computedList.AsQueryable();

                // Type filter specific scopes
                if (filterType == "Transfer In")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Transfer" && t.IsCredit);
                }
                else if (filterType == "Transfer Out")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Transfer" && !t.IsCredit);
                }
                else if (filterType == "Interest Credit")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Interest");
                }
                else if (filterType == "Fee")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Fee");
                }
                else if (filterType == "Charge")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Charge");
                }
                else if (filterType == "Reversal")
                {
                    filteredList = filteredList.Where(t => t.TransactionType == "Reversal");
                }

                // Min amount filter
                if (decimal.TryParse(txtMinAmount.Text, out decimal minAmt))
                {
                    filteredList = filteredList.Where(t => t.Amount >= minAmt);
                }

                // Max amount filter
                if (decimal.TryParse(txtMaxAmount.Text, out decimal maxAmt))
                {
                    filteredList = filteredList.Where(t => t.Amount <= maxAmt);
                }

                // Search Reference
                string searchVal = txtSearchRef.Text.Trim();
                if (!string.IsNullOrEmpty(searchVal))
                {
                    filteredList = filteredList.Where(t => t.TransactionNumber.Contains(searchVal) || t.TransactionId.ToString().Contains(searchVal));
                }

                var finalBindList = filteredList.ToList();

                // 5. Calculate statistics summary values
                int totalCount = finalBindList.Count;
                decimal totalCredits = finalBindList.Where(t => t.IsCredit).Sum(t => t.Amount);
                decimal totalDebits = finalBindList.Where(t => !t.IsCredit).Sum(t => t.Amount);
                decimal totalFees = finalBindList.Where(t => t.TransactionType == "Fee" || t.TransactionType == "Charge").Sum(t => t.Amount);
                decimal interestEarned = finalBindList.Where(t => t.TransactionType == "Interest").Sum(t => t.Amount);
                decimal netCashFlow = totalCredits - totalDebits;

                litSummaryTotalCount.Text = totalCount.ToString();
                litSummaryTotalCredits.Text = $"\u20B9{totalCredits:N2}";
                litSummaryTotalDebits.Text = $"\u20B9{totalDebits:N2}";
                litSummaryTotalFees.Text = $"\u20B9{totalFees:N2}";
                litSummaryInterestEarned.Text = $"\u20B9{interestEarned:N2}";

                if (netCashFlow >= 0)
                {
                    litSummaryNetCashFlow.Text = $"<span style='color: var(--accent-success); font-weight:700;'>+\u20B9{netCashFlow:N2}</span>";
                }
                else
                {
                    litSummaryNetCashFlow.Text = $"<span style='color: var(--accent-danger); font-weight:700;'>-\u20B9{Math.Abs(netCashFlow):N2}</span>";
                }

                litOverTitleBadge.Text = $"<span class='counter-pill' style='border-color: rgba(37,99,235,0.2);'><i class='fa-solid fa-receipt' style='color: var(--accent-primary); margin-right: 6px;'></i>{totalCount} Items</span>";

                gvFullLedger.DataSource = finalBindList;
                gvFullLedger.DataBind();
            }
            else
            {
                ShowErrorMessage("Failed to query account details: " + accResponse.Message);
            }
        }

        protected void btnApplyFilters_Click(object sender, EventArgs e)
        {
            Page.Validate("LedgerFilterGroup");
            if (!Page.IsValid) return;

            LoadAccountDetails();
        }

        protected void btnClearFilters_Click(object sender, EventArgs e)
        {
            ddlFilterType.SelectedIndex = 0;
            txtFromDate.Text = "";
            txtToDate.Text = "";
            txtMinAmount.Text = "";
            txtMaxAmount.Text = "";
            txtSearchRef.Text = "";
            LoadAccountDetails();
        }

        protected void btnDownloadStatement_Click(object sender, EventArgs e)
        {
            pnlError.Visible = false;

            string format = ddlExportFormat.SelectedValue;
            string scope = ddlExportScope.SelectedValue;
            string token = Session["Token"].ToString();
            string activeId = Session["ActiveAccountId"]?.ToString();

            if (string.IsNullOrEmpty(activeId)) return;

            int accountId = Convert.ToInt32(activeId);
            var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();
            if (!accResponse.Success || accResponse.Data == null) return;

            var acc = accResponse.Data;

            // Determine date constraints based on scope
            DateTime? fromDate = null;
            DateTime? toDate = DateTime.UtcNow;

            if (scope == "Mini")
            {
                fromDate = DateTime.UtcNow.AddDays(-7);
            }
            else if (scope == "Monthly")
            {
                fromDate = DateTime.UtcNow.AddDays(-30);
            }
            else // Custom
            {
                if (DateTime.TryParse(txtFromDate.Text, out DateTime parsedFrom)) fromDate = parsedFrom;
                if (DateTime.TryParse(txtToDate.Text, out DateTime parsedTo)) toDate = parsedTo;
            }

            string url = $"transactions/history?accountId={accountId}";
            if (fromDate.HasValue) url += $"&fromDate={fromDate.Value:yyyy-MM-dd}";
            if (toDate.HasValue) url += $"&toDate={toDate.Value:yyyy-MM-dd}";

            var txnResponse = ApiClient.GetAsync<List<TransactionDto>>(url, token).GetAwaiter().GetResult();
            var list = txnResponse.Data ?? new List<TransactionDto>();

            // Calculate running balance backward
            var sortedTxns = list.OrderBy(t => t.CreatedAt).ToList();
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
            displayList.Reverse();

            // Export format mappings
            string contentType = "text/plain";
            string filename = $"Statement_{acc.AccountNumber}_{DateTime.UtcNow:yyyyMMdd}";
            string output = "";

            if (format == "CSV")
            {
                contentType = "text/csv";
                filename += ".csv";
                output = "Date & Time,Transaction Code,Type,Remarks,Debit,Credit,Running Balance,Status\n";
                foreach (var item in displayList)
                {
                    string debitVal = !item.IsCredit ? $"\u20B9{item.Amount:F2}" : "";
                    string creditVal = item.IsCredit ? $"\u20B9{item.Amount:F2}" : "";
                    output += $"{item.CreatedAt:yyyy-MM-dd HH:mm},{item.TransactionNumber},{item.TransactionType},\"{item.Remarks}\",{debitVal},{creditVal},\u20B9{item.RunningBalance:F2},{item.Status}\n";
                }
            }
            else if (format == "JSON")
            {
                contentType = "application/json";
                filename += ".json";
                output = JsonConvert.SerializeObject(new
                {
                    StatementScope = scope,
                    GeneratedAt = DateTime.UtcNow,
                    AccountDetails = new { acc.AccountNumber, acc.AccountType, acc.Balance, acc.Status },
                    Transactions = displayList
                }, Formatting.Indented);
            }
            else // PDF Mock ASCII Statement
            {
                contentType = "text/plain";
                filename += ".txt";
                output = "========================================================================\n" +
                         "                 APEX BANKING DIGITAL STATEMENT                         \n" +
                         "========================================================================\n" +
                         $"Account Number : {acc.AccountNumber}\n" +
                         $"Account Type   : {acc.AccountType}\n" +
                         $"Current Balance: \u20B9{acc.Balance:N2}\n" +
                         $"Report Scope   : {scope} Statement\n" +
                         $"Generated Date : {DateTime.UtcNow:dd MMM yyyy HH:mm} UTC\n" +
                         "------------------------------------------------------------------------\n" +
                         "Date & Time       Code         Type      Description    Amount    Balance\n" +
                         "------------------------------------------------------------------------\n";
                foreach (var item in displayList)
                {
                    string sign = item.IsCredit ? "+" : "-";
                    output += $"{item.CreatedAt:yyyy-MM-dd HH:mm}  {item.TransactionNumber.PadRight(12)} {item.TransactionType.PadRight(8)} {item.Remarks.PadRight(14)} {sign}\u20B9{item.Amount:F2}   \u20B9{item.RunningBalance:F2}\n";
                }
                output += "========================================================================\n" +
                          "End of Statement. Thank you for choosing Apex Bank.                     \n" +
                          "========================================================================\n";
            }

            Response.Clear();
            Response.ContentType = contentType;
            Response.AddHeader("content-disposition", $"attachment;filename={filename}");
            Response.Write(output);
            Response.End();
        }

        protected void btnGenerateStatement_Click(object sender, EventArgs e)
        {
            // Set success notification feedback on generating statements
            Session["SuccessFeedback"] = "Statement report compiled successfully. Click 'Download' to fetch the statement file.";
            LoadAccountDetails();
        }

        private void ShowErrorMessage(string msg)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(msg);
        }
    }

    public class TransactionDisplayItem
    {
        public long TransactionId { get; set; }
        public string TransactionNumber { get; set; }
        public string TransactionType { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsCredit { get; set; }
        public decimal RunningBalance { get; set; }
    }
}