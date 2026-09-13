using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class Transfer : System.Web.UI.Page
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
                InitializeTransferPage();
            }
        }

        private void InitializeTransferPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();

            // 1. SAFEGUARD GUARD GATES: Block FDs from accessing transfers
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                pnlTransferForm.Visible = false;
                pnlLockedWarning.Visible = true;
                litLockedWarningText.Text = "Transactions are prohibited on Fixed Deposit profiles. Please select a Savings or Checking account using the top account selector to transfer funds.";
                return;
            }

            pnlTransferForm.Visible = true;
            pnlLockedWarning.Visible = false;

            string token = Session["Token"].ToString();
            int accountId = Convert.ToInt32(activeId);

            // Default fallback variables
            decimal limit = 50000m;
            decimal remainingToday = 50000m;

            // Fetch active account info
            var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();
            if (accResponse.Success && accResponse.Data != null)
            {
                var acc = accResponse.Data;
                litSourceAcc.Text = acc.AccountNumber;
                litSourceAccType.Text = acc.AccountType;
                litSourceBalance.Text = $"\u20B9{acc.Balance:N2}";
                litSourceAccStatus.Text = acc.Status;

                limit = acc.AccountType == "Savings" ? 50000m : 500000m;
                litLimitNote.Text = $"<span class=\"p2p-limit-tag\">The single transfer cap for your {acc.AccountType} account is \u20B9{limit:N2}.</span>";

                // Fetch transaction history to calculate today's remaining cap
                decimal spentToday = 0;
                var historyRes = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={accountId}", token).GetAwaiter().GetResult();
                if (historyRes.Success && historyRes.Data != null)
                {
                    var today = DateTime.UtcNow.Date;
                    spentToday = historyRes.Data
                        .Where(t => t.TransactionType == "Transfer" && t.Status == "Success" && t.CreatedAt.Date == today)
                        .Sum(t => t.Amount);
                }
                remainingToday = Math.Max(0, limit - spentToday);

                // Register client-side variables for real-time validation checks
                string script = $"var srcBalance = {acc.Balance}; var srcMinBalance = {acc.MinimumBalance}; var srcLimit = {limit}; var srcRemaining = {remainingToday}; var isSrcActive = {(acc.Status == "Active").ToString().ToLower()}; var srcStatus = '{acc.Status}';";
                ClientScript.RegisterStartupScript(this.GetType(), "ValidationData", script, true);
            }

            // Fetch and bind beneficiaries dropdown
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            var benResponse = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlBeneficiary.Items.Clear();
            ddlBeneficiary.Items.Add(new ListItem("Select Recipient", ""));

            ddlCardBeneficiary.Items.Clear();
            ddlCardBeneficiary.Items.Add(new ListItem("Select Recipient", ""));

            string preselectedVal = Session["PreselectedBeneficiaryValue"]?.ToString();

            if (benResponse.Success && benResponse.Data != null)
            {
                foreach (var ben in benResponse.Data)
                {
                    if (ben.IsActive)
                    {
                        // Encode full recipient metadata inside the ListItem Value using the pipeline separator
                        string valVal = $"{ben.AccountNumber}|{ben.BeneficiaryName}|{ben.Nickname ?? "No Nickname"}|{ben.BankName ?? "Apex Trust"}|{ben.IFSCCode ?? "N/A"}|{(ben.IsActive ? "Verified" : "Pending")}";
                        string text = string.IsNullOrEmpty(ben.Nickname)
                            ? $"{ben.BeneficiaryName} ({ben.AccountNumber})"
                            : $"{ben.Nickname} - {ben.BeneficiaryName} ({ben.AccountNumber})";

                        var item1 = new ListItem(text, valVal);
                        var item2 = new ListItem(text, valVal);
                        if (!string.IsNullOrEmpty(preselectedVal) && valVal == preselectedVal)
                        {
                            item1.Selected = true;
                            item2.Selected = true;
                        }
                        ddlBeneficiary.Items.Add(item1);
                        ddlCardBeneficiary.Items.Add(item2);
                    }
                }
            }

            // Clear session variable after bind
            Session["PreselectedBeneficiaryValue"] = null;
        }

        protected void btnExecuteTransfer_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                ShowErrorMessage("Fund transfers are prohibited on Fixed Deposit profiles.");
                return;
            }

            int fromAccountId = Convert.ToInt32(activeId);
            string token = Session["Token"].ToString();

            var accCheck = ApiClient.GetAsync<AccountDto>($"accounts/{fromAccountId}", token).GetAwaiter().GetResult();
            if (accCheck.Success && accCheck.Data != null && accCheck.Data.Status != "Active")
            {
                ShowErrorMessage("The account you have selected is closed or freezed, so please make sure that to select an active account.");
                return;
            }

            string payeeType = hfNetPayeeType.Value;
            string toAccNum = "";
            string destName = "";
            string amountStr = txtAmount.Text.Trim();
            string remarks = txtRemarks.Text.Trim();

            if (payeeType == "manual")
            {
                toAccNum = txtNetDestAccount.Text.Trim();
                string toAccConfirm = txtNetDestAccountConfirm.Text.Trim();
                destName = txtNetDestName.Text.Trim();

                if (string.IsNullOrEmpty(toAccNum))
                {
                    ShowErrorMessage("Recipient account number is required.");
                    return;
                }
                if (toAccNum != toAccConfirm)
                {
                    ShowErrorMessage("Recipient account number and confirmation account number do not match.");
                    return;
                }
                if (string.IsNullOrEmpty(destName))
                {
                    ShowErrorMessage("Recipient name is required.");
                    return;
                }
            }
            else
            {
                string selectedVal = ddlBeneficiary.SelectedValue;
                if (string.IsNullOrEmpty(selectedVal))
                {
                    ShowErrorMessage("Please select a beneficiary.");
                    return;
                }
                string[] valParts = selectedVal.Split('|');
                toAccNum = valParts[0];
                destName = valParts[1];
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid transfer amount greater than zero.");
                return;
            }

            // Locate receiver account details via search api
            var searchResponse = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={toAccNum}", token).GetAwaiter().GetResult();
            if (!searchResponse.Success || searchResponse.Data == null)
            {
                ShowErrorMessage("Recipient account was not found. Please review beneficiary specifications.");
                return;
            }
            if (searchResponse.Data.Status != "Active")
            {
                ShowErrorMessage("Recipient account is not active.");
                return;
            }
            if (payeeType == "manual")
            {
                if (destName != searchResponse.Data.CustomerName)
                {
                    ShowErrorMessage("Recipient name does not match verified account records. Transfer blocked.");
                    return;
                }
            }

            var payload = new
            {
                FromAccountId = fromAccountId,
                ToAccountId = searchResponse.Data.AccountId,
                Amount = amount,
                Remarks = string.IsNullOrEmpty(remarks) ? "P2P Fund Transfer" : remarks
            };

            var transferResponse = ApiClient.PostAsync<object, object>("transactions/transfer", payload, token).GetAwaiter().GetResult();

            if (transferResponse.Success)
            {
                ShowSuccessMessage($"Successfully transferred \u20B9{amount:N2} to account {toAccNum}!");
                txtAmount.Text = "";
                txtRemarks.Text = "";
                txtNetDestAccount.Text = "";
                txtNetDestAccountConfirm.Text = "";
                txtNetDestName.Text = "";
                InitializeTransferPage();
            }
            else
            {
                ShowErrorMessage(transferResponse.Message ?? "Failed to execute transfer. Please try again.");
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

        protected void btnExecuteCardTransfer_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();
            if (!string.IsNullOrEmpty(activeId) && !activeId.StartsWith("FD_"))
            {
                int fromAccountId = Convert.ToInt32(activeId);
                string chkToken = Session["Token"].ToString();
                var accCheck = ApiClient.GetAsync<AccountDto>($"accounts/{fromAccountId}", chkToken).GetAwaiter().GetResult();
                if (accCheck.Success && accCheck.Data != null && accCheck.Data.Status != "Active")
                {
                    ShowErrorMessage("The account you have selected is closed or freezed, so please make sure that to select an active account.");
                    return;
                }
            }

            string cardNumber = txtCardNumber.Text.Trim();
            string expiryDate = txtExpiryDate.Text.Trim();
            string cvv = txtCvv.Text.Trim();
            string pin = txtCardPin.Text.Trim();
            string toAccountNumber = "";
            string destName = "";
            string cardPayeeType = hfCardPayeeType.Value;
            string amountStr = txtCardAmount.Text.Trim();
            string remarks = txtCardRemarks.Text.Trim();

            if (string.IsNullOrEmpty(cardNumber))
            {
                ShowErrorMessage("Card number is required.");
                return;
            }
            if (string.IsNullOrEmpty(expiryDate) || !expiryDate.Contains("/"))
            {
                ShowErrorMessage("Valid expiry date (MM/YY) is required.");
                return;
            }
            if (cvv.Length != 3)
            {
                ShowErrorMessage("3-digit CVV code is required.");
                return;
            }
            if (pin.Length != 4)
            {
                ShowErrorMessage("4-digit card PIN is required.");
                return;
            }

            if (cardPayeeType == "registered")
            {
                string selectedVal = ddlCardBeneficiary.SelectedValue;
                if (string.IsNullOrEmpty(selectedVal))
                {
                    ShowErrorMessage("Please select a beneficiary.");
                    return;
                }
                string[] parts = selectedVal.Split('|');
                toAccountNumber = parts[0];
                destName = parts[1];
            }
            else
            {
                toAccountNumber = txtCardDestAccount.Text.Trim();
                string toAccountConfirm = txtCardDestAccountConfirm.Text.Trim();
                destName = txtCardDestName.Text.Trim();

                if (string.IsNullOrEmpty(toAccountNumber))
                {
                    ShowErrorMessage("Recipient account number is required.");
                    return;
                }
                if (toAccountNumber != toAccountConfirm)
                {
                    ShowErrorMessage("Recipient account number and confirmation account number do not match.");
                    return;
                }
                if (string.IsNullOrEmpty(destName))
                {
                    ShowErrorMessage("Recipient name is required.");
                    return;
                }
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid transfer amount greater than zero.");
                return;
            }

            string token = Session["Token"].ToString();

            // Locate receiver account details via search api
            var searchResponse = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={toAccountNumber}", token).GetAwaiter().GetResult();
            if (!searchResponse.Success || searchResponse.Data == null)
            {
                ShowErrorMessage("Recipient account was not found. Please review beneficiary specifications.");
                return;
            }
            if (searchResponse.Data.Status != "Active")
            {
                ShowErrorMessage("Recipient account is not active.");
                return;
            }
            if (cardPayeeType == "manual")
            {
                if (destName != searchResponse.Data.CustomerName)
                {
                    ShowErrorMessage("Recipient name does not match verified account records. Transfer blocked.");
                    return;
                }
            }

            var payload = new
            {
                CardNumber = cardNumber,
                ExpiryDate = expiryDate,
                Cvv = cvv,
                Pin = pin,
                ToAccountNumber = toAccountNumber,
                Amount = amount,
                Remarks = string.IsNullOrEmpty(remarks) ? "Card Transfer Payment" : remarks
            };

            var response = ApiClient.PostAsync<object, object>("cards/transfer", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Successfully transferred funds via card!");
                txtCardNumber.Text = "";
                txtExpiryDate.Text = "";
                txtCvv.Text = "";
                txtCardPin.Text = "";
                txtCardDestAccount.Text = "";
                txtCardDestAccountConfirm.Text = "";
                txtCardDestName.Text = "";
                txtCardAmount.Text = "";
                txtCardRemarks.Text = "";
                InitializeTransferPage();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to process card payment transfer.");
            }
        }
    }

    public class BeneficiaryDisplayDto
    {
        public int BeneficiaryId { get; set; }
        public string Nickname { get; set; }
        public string BeneficiaryType { get; set; }
        public string BankName { get; set; }
        public string IFSCCode { get; set; }
        public bool IsActive { get; set; }
        public string AccountNumber { get; set; }
        public string BeneficiaryName { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    public class SearchAccountResult
    {
        public int AccountId { get; set; }
        public string AccountNumber { get; set; }
        public string AccountType { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; }
        public string CustomerName { get; set; }
    }
}