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
        private decimal SourceBalance
        {
            get => ViewState["SourceBalance"] != null ? (decimal)ViewState["SourceBalance"] : 0m;
            set => ViewState["SourceBalance"] = value;
        }

        private decimal SourceMinBalance
        {
            get => ViewState["SourceMinBalance"] != null ? (decimal)ViewState["SourceMinBalance"] : 0m;
            set => ViewState["SourceMinBalance"] = value;
        }

        private decimal SourceDailyLimit
        {
            get => ViewState["SourceDailyLimit"] != null ? (decimal)ViewState["SourceDailyLimit"] : 50000m;
            set => ViewState["SourceDailyLimit"] = value;
        }

        private decimal SourceRemainingLimit
        {
            get => ViewState["SourceRemainingLimit"] != null ? (decimal)ViewState["SourceRemainingLimit"] : 50000m;
            set => ViewState["SourceRemainingLimit"] = value;
        }

        private string SourceStatus
        {
            get => ViewState["SourceStatus"]?.ToString() ?? "Active";
            set => ViewState["SourceStatus"] = value;
        }

        private string SourceAccountNumber
        {
            get => ViewState["SourceAccountNumber"]?.ToString() ?? "";
            set => ViewState["SourceAccountNumber"] = value;
        }

        private string SourceAccountType
        {
            get => ViewState["SourceAccountType"]?.ToString() ?? "";
            set => ViewState["SourceAccountType"] = value;
        }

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

            decimal limit = 50000m;
            decimal remainingToday = 50000m;

            // Fetch active account info
            var accResponse = ApiClient.GetAsync<AccountDto>($"accounts/{accountId}", token).GetAwaiter().GetResult();
            if (accResponse.Success && accResponse.Data != null)
            {
                var acc = accResponse.Data;
                SourceAccountNumber = acc.AccountNumber;
                SourceAccountType = acc.AccountType;
                SourceBalance = acc.Balance;
                SourceMinBalance = acc.MinimumBalance;
                SourceStatus = acc.Status;

                litSourceAcc.Text = acc.AccountNumber;
                litSourceAccType.Text = acc.AccountType;
                litSourceBalance.Text = $"\u20B9{acc.Balance:N2}";
                litSourceAccStatus.Text = acc.Status;

                limit = acc.AccountType == "Savings" ? 50000m : 500000m;
                SourceDailyLimit = limit;
                litLimitNote.Text = $"<span class=\"p2p-limit-tag\">The single transfer cap for your {acc.AccountType} account is \u20B9{limit:N2}.</span>";
                litRuleLimitTop.Text = $"\u20B9{limit:N2}";
                litRulesLimitBottom.Text = $"\u20B9{limit:N0}/day";
                litRulesMinBottom.Text = $"\u20B9{acc.MinimumBalance:N2}";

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
                SourceRemainingLimit = remainingToday;
                litRemainingToday.Text = $"\u20B9{remainingToday:N2}";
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

            // Handle pre-selected beneficiary display if any
            if (!string.IsNullOrEmpty(ddlBeneficiary.SelectedValue))
            {
                ApplyBeneficiarySelection(ddlBeneficiary.SelectedValue, false);
            }

            UpdateValidationChecklist();
        }

        #region Tab Switching
        protected void btnTabNetBanking_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "net-banking";
            btnTabNetBanking.CssClass = "tab-btn active";
            btnTabCardPayment.CssClass = "tab-btn";
            pnlSecNetBanking.Visible = true;
            pnlSecCardPayment.Visible = false;
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            UpdateValidationChecklist();
        }

        protected void btnTabCardPayment_Click(object sender, EventArgs e)
        {
            hfActiveTab.Value = "card-payment";
            btnTabNetBanking.CssClass = "tab-btn";
            btnTabCardPayment.CssClass = "tab-btn active";
            pnlSecNetBanking.Visible = false;
            pnlSecCardPayment.Visible = true;
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
        }
        #endregion

        #region Payee Type Toggles (Net Banking & Card)
        protected void rbNetPayee_CheckedChanged(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearNetValidationErrors();

            if (rbNetRegistered.Checked)
            {
                hfNetPayeeType.Value = "registered";
                pnlNetRegisteredPayee.Visible = true;
                pnlNetManualPayee.Visible = false;
                ApplyBeneficiarySelection(ddlBeneficiary.SelectedValue, false);
            }
            else
            {
                hfNetPayeeType.Value = "manual";
                pnlNetRegisteredPayee.Visible = false;
                pnlNetManualPayee.Visible = true;
                CheckManualNetAccount();
            }

            UpdateValidationChecklist();
        }

        protected void rbCardPayee_CheckedChanged(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearCardValidationErrors();

            if (rbCardRegistered.Checked)
            {
                hfCardPayeeType.Value = "registered";
                pnlCardRegisteredPayee.Visible = true;
                pnlCardManualPayee.Visible = false;
                ApplyBeneficiarySelection(ddlCardBeneficiary.SelectedValue, true);
            }
            else
            {
                hfCardPayeeType.Value = "manual";
                pnlCardRegisteredPayee.Visible = false;
                pnlCardManualPayee.Visible = true;
                CheckManualCardAccount();
            }
        }
        #endregion

        #region Beneficiary DropDown Changed
        protected void ddlBeneficiary_SelectedIndexChanged(object sender, EventArgs e)
        {
            errNetBeneficiary.Visible = false;
            ApplyBeneficiarySelection(ddlBeneficiary.SelectedValue, false);
            UpdateValidationChecklist();
        }

        protected void ddlCardBeneficiary_SelectedIndexChanged(object sender, EventArgs e)
        {
            errCardBeneficiary.Visible = false;
            ApplyBeneficiarySelection(ddlCardBeneficiary.SelectedValue, true);
        }

        private void ApplyBeneficiarySelection(string val, bool isCard)
        {
            if (string.IsNullOrEmpty(val))
            {
                if (isCard)
                {
                    pnlCardRecipientCard.Visible = false;
                }
                else
                {
                    pnlNetRecipientCard.Visible = false;
                }
                return;
            }

            string[] parts = val.Split('|');
            if (parts.Length >= 4)
            {
                if (isCard)
                {
                    litCardRecAccount.Text = parts[0];
                    litCardRecName.Text = parts[1];
                    litCardRecNickname.Text = parts[2];
                    litCardRecBank.Text = parts[3];
                    pnlCardRecipientCard.Visible = true;
                }
                else
                {
                    litRecAccount.Text = parts[0];
                    litRecName.Text = parts[1];
                    litRecNickname.Text = parts[2];
                    litRecBank.Text = parts[3];
                    pnlNetRecipientCard.Visible = true;
                }
            }
        }
        #endregion

        #region Manual Account Number Lookup & Verification
        protected void txtNetDestAccount_TextChanged(object sender, EventArgs e)
        {
            CheckManualNetAccount();
            UpdateValidationChecklist();
        }

        private void CheckManualNetAccount()
        {
            errNetDestAccount.Visible = false;
            errNetDestAccountConfirm.Visible = false;
            errNetDestName.Visible = false;

            string accNum = txtNetDestAccount.Text.Trim();
            string accConfirm = txtNetDestAccountConfirm.Text.Trim();

            if (string.IsNullOrEmpty(accNum))
            {
                txtNetDestName.Text = "";
                pnlNetRecipientCard.Visible = false;
                return;
            }

            if (!string.IsNullOrEmpty(accConfirm) && accNum != accConfirm)
            {
                errNetDestAccountConfirm.Visible = true;
                txtNetDestName.Text = "";
                pnlNetRecipientCard.Visible = false;
                return;
            }

            if (string.IsNullOrEmpty(accConfirm))
            {
                txtNetDestName.Text = "";
                pnlNetRecipientCard.Visible = false;
                return;
            }

            // Both match, verify with backend
            string token = Session["Token"].ToString();
            var searchRes = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={accNum}", token).GetAwaiter().GetResult();
            if (searchRes.Success && searchRes.Data != null)
            {
                if (searchRes.Data.Status != "Active")
                {
                    txtNetDestName.Text = "";
                    pnlNetRecipientCard.Visible = false;
                    errNetDestName.Text = "Recipient account is inactive or frozen.";
                    errNetDestName.Visible = true;
                    return;
                }

                txtNetDestName.Text = searchRes.Data.CustomerName;
                litRecAccount.Text = searchRes.Data.AccountNumber;
                litRecName.Text = searchRes.Data.CustomerName;
                litRecNickname.Text = "Manual Entry";
                litRecBank.Text = "Apex Trust";
                pnlNetRecipientCard.Visible = true;
            }
            else
            {
                txtNetDestName.Text = "";
                pnlNetRecipientCard.Visible = false;
                errNetDestName.Text = "Recipient account was not found. Please review account number.";
                errNetDestName.Visible = true;
            }
        }

        protected void txtCardDestAccount_TextChanged(object sender, EventArgs e)
        {
            CheckManualCardAccount();
        }

        private void CheckManualCardAccount()
        {
            errCardDestAccount.Visible = false;
            errCardDestAccountConfirm.Visible = false;
            errCardDestName.Visible = false;

            string accNum = txtCardDestAccount.Text.Trim();
            string accConfirm = txtCardDestAccountConfirm.Text.Trim();

            if (string.IsNullOrEmpty(accNum))
            {
                txtCardDestName.Text = "";
                pnlCardRecipientCard.Visible = false;
                return;
            }

            if (!string.IsNullOrEmpty(accConfirm) && accNum != accConfirm)
            {
                errCardDestAccountConfirm.Visible = true;
                txtCardDestName.Text = "";
                pnlCardRecipientCard.Visible = false;
                return;
            }

            if (string.IsNullOrEmpty(accConfirm))
            {
                txtCardDestName.Text = "";
                pnlCardRecipientCard.Visible = false;
                return;
            }

            // Both match, verify with backend
            string token = Session["Token"].ToString();
            var searchRes = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={accNum}", token).GetAwaiter().GetResult();
            if (searchRes.Success && searchRes.Data != null)
            {
                if (searchRes.Data.Status != "Active")
                {
                    txtCardDestName.Text = "";
                    pnlCardRecipientCard.Visible = false;
                    errCardDestName.Text = "Recipient account is inactive or frozen.";
                    errCardDestName.Visible = true;
                    return;
                }

                txtCardDestName.Text = searchRes.Data.CustomerName;
                litCardRecAccount.Text = searchRes.Data.AccountNumber;
                litCardRecName.Text = searchRes.Data.CustomerName;
                litCardRecNickname.Text = "Manual Entry";
                litCardRecBank.Text = "Apex Trust";
                pnlCardRecipientCard.Visible = true;
            }
            else
            {
                txtCardDestName.Text = "";
                pnlCardRecipientCard.Visible = false;
                errCardDestName.Text = "Recipient account was not found. Please review account number.";
                errCardDestName.Visible = true;
            }
        }
        #endregion

        #region Amount Changed & Dynamic 5-Point Checklist
        protected void txtAmount_TextChanged(object sender, EventArgs e)
        {
            errNetAmount.Visible = false;
            string amtStr = txtAmount.Text.Trim();
            if (decimal.TryParse(amtStr, out decimal amt) && amt > 0)
            {
                litExpectedDebit.Text = $"\u20B9{amt:N2}";
            }
            else
            {
                litExpectedDebit.Text = "\u20B90.00";
            }
            UpdateValidationChecklist();
        }

        private bool UpdateValidationChecklist()
        {
            bool isActive = SourceStatus == "Active";
            bool isVerified = pnlNetRecipientCard.Visible;

            string amtStr = txtAmount.Text.Trim();
            bool hasAmt = decimal.TryParse(amtStr, out decimal amt) && amt > 0;

            bool isBalPass = hasAmt && amt <= SourceBalance;
            bool isBalFail = hasAmt && amt > SourceBalance;

            bool isLimitPass = hasAmt && amt <= SourceRemainingLimit;
            bool isLimitFail = hasAmt && amt > SourceRemainingLimit;

            bool isMinBalPass = hasAmt && (SourceBalance - amt) >= SourceMinBalance;
            bool isMinBalFail = hasAmt && (SourceBalance - amt) < SourceMinBalance;

            // 1. Account Active
            SetChecklistItem(pnlCheckActive, litCheckActiveIcon, isActive, !isActive);

            // 2. Beneficiary Verified
            SetChecklistItem(pnlCheckVerified, litCheckVerifiedIcon, isVerified, false);

            // 3. Sufficient Balance
            SetChecklistItem(pnlCheckBalance, litCheckBalanceIcon, isBalPass, isBalFail);

            // 4. Daily Limit
            SetChecklistItem(pnlCheckLimit, litCheckLimitIcon, isLimitPass, isLimitFail);

            // 5. Minimum Balance
            SetChecklistItem(pnlCheckMinBal, litCheckMinBalIcon, isMinBalPass, isMinBalFail);

            return isActive && isVerified && isBalPass && isLimitPass && isMinBalPass;
        }

        private void SetChecklistItem(Panel pnl, Literal lit, bool pass, bool fail)
        {
            if (pass)
            {
                pnl.CssClass = "validation-check-item val-pass";
                lit.Text = "<i class=\"fa-regular fa-circle-check\"></i>";
            }
            else if (fail)
            {
                pnl.CssClass = "validation-check-item val-fail";
                lit.Text = "<i class=\"fa-regular fa-circle-xmark\"></i>";
            }
            else
            {
                pnl.CssClass = "validation-check-item val-neutral";
                lit.Text = "<i class=\"fa-regular fa-circle-question\"></i>";
            }
        }
        #endregion

        #region Clear Error Helpers
        private void ClearNetValidationErrors()
        {
            errNetBeneficiary.Visible = false;
            errNetDestAccount.Visible = false;
            errNetDestAccountConfirm.Visible = false;
            errNetDestName.Visible = false;
            errNetAmount.Visible = false;
            errNetChecklist.Visible = false;
        }

        private void ClearCardValidationErrors()
        {
            errCardNumber.Visible = false;
            errCardExpiry.Visible = false;
            errCardCvv.Visible = false;
            errCardPin.Visible = false;
            errCardBeneficiary.Visible = false;
            errCardDestAccount.Visible = false;
            errCardDestAccountConfirm.Visible = false;
            errCardDestName.Visible = false;
            errCardAmount.Visible = false;
        }
        #endregion

        #region Initiation Click Handlers (Open Review Modal)
        protected void btnInitiateNetTransfer_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearNetValidationErrors();

            bool hasError = false;

            string payeeType = hfNetPayeeType.Value;
            string toAccNum = "";
            string toName = "";

            if (payeeType == "registered")
            {
                if (string.IsNullOrEmpty(ddlBeneficiary.SelectedValue))
                {
                    errNetBeneficiary.Visible = true;
                    hasError = true;
                }
                else
                {
                    string[] parts = ddlBeneficiary.SelectedValue.Split('|');
                    toAccNum = parts[0];
                    toName = parts[1];
                }
            }
            else
            {
                toAccNum = txtNetDestAccount.Text.Trim();
                string toAccConfirm = txtNetDestAccountConfirm.Text.Trim();
                toName = txtNetDestName.Text.Trim();

                if (string.IsNullOrEmpty(toAccNum))
                {
                    errNetDestAccount.Visible = true;
                    hasError = true;
                }
                if (string.IsNullOrEmpty(toAccConfirm) || toAccNum != toAccConfirm)
                {
                    errNetDestAccountConfirm.Visible = true;
                    hasError = true;
                }
                if (string.IsNullOrEmpty(toName))
                {
                    errNetDestName.Visible = true;
                    hasError = true;
                }
            }

            decimal amount = 0;
            string amountStr = txtAmount.Text.Trim();
            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out amount) || amount <= 0)
            {
                errNetAmount.Visible = true;
                hasError = true;
            }

            bool checklistValid = UpdateValidationChecklist();
            if (!checklistValid)
            {
                errNetChecklist.Visible = true;
                hasError = true;
            }

            if (hasError)
            {
                return;
            }

            // Populate Modal
            litModalFrom.Text = $"{SourceAccountNumber} ({SourceAccountType})";
            litModalTo.Text = $"{toName} ({toAccNum})";
            litModalAmount.Text = $"\u20B9{amount:N2}";
            litModalRemarks.Text = string.IsNullOrEmpty(txtRemarks.Text.Trim()) ? "P2P Fund Transfer" : txtRemarks.Text.Trim();
            litModalExpected.Text = $"\u20B9{amount:N2}";
            litModalType.Text = "Net Banking (Internal)";

            pnlReviewModal.Visible = true;
        }

        protected void btnInitiateCardTransfer_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearCardValidationErrors();

            bool hasError = false;

            string cardNum = txtCardNumber.Text.Replace(" ", "").Trim();
            string expiry = txtExpiryDate.Text.Trim();
            string cvv = txtCvv.Text.Trim();
            string pin = txtCardPin.Text.Trim();

            if (string.IsNullOrEmpty(cardNum) || cardNum.Length < 15 || !cardNum.All(char.IsDigit))
            {
                errCardNumber.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(expiry) || !expiry.Contains("/") || expiry.Length < 4)
            {
                errCardExpiry.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(cvv) || cvv.Length != 3 || !cvv.All(char.IsDigit))
            {
                errCardCvv.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
            {
                errCardPin.Visible = true;
                hasError = true;
            }

            string cardPayeeType = hfCardPayeeType.Value;
            string toAccNum = "";
            string toName = "";

            if (cardPayeeType == "registered")
            {
                if (string.IsNullOrEmpty(ddlCardBeneficiary.SelectedValue))
                {
                    errCardBeneficiary.Visible = true;
                    hasError = true;
                }
                else
                {
                    string[] parts = ddlCardBeneficiary.SelectedValue.Split('|');
                    toAccNum = parts[0];
                    toName = parts[1];
                }
            }
            else
            {
                toAccNum = txtCardDestAccount.Text.Trim();
                string toAccConfirm = txtCardDestAccountConfirm.Text.Trim();
                toName = txtCardDestName.Text.Trim();

                if (string.IsNullOrEmpty(toAccNum))
                {
                    errCardDestAccount.Visible = true;
                    hasError = true;
                }
                if (string.IsNullOrEmpty(toAccConfirm) || toAccNum != toAccConfirm)
                {
                    errCardDestAccountConfirm.Visible = true;
                    hasError = true;
                }
                if (string.IsNullOrEmpty(toName))
                {
                    errCardDestName.Visible = true;
                    hasError = true;
                }
            }

            decimal amount = 0;
            string amountStr = txtCardAmount.Text.Trim();
            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out amount) || amount <= 0)
            {
                errCardAmount.Visible = true;
                hasError = true;
            }

            if (hasError)
            {
                return;
            }

            // Verify Card Status: Blocked, Replaced, or Inactive cards are disallowed
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            var customerCards = ApiClient.GetAsync<List<CardDisplayDto>>($"cards/customer/{customerId}", token).GetAwaiter().GetResult();
            if (customerCards.Success && customerCards.Data != null)
            {
                string maskedPattern = cardNum.Length >= 8 
                    ? $"{cardNum.Substring(0, 4)}-xxxx-xxxx-{cardNum.Substring(cardNum.Length - 4)}" 
                    : "";
                var matchedCard = customerCards.Data.FirstOrDefault(c => c.CardNumberMasked == maskedPattern);
                if (matchedCard != null)
                {
                    if (matchedCard.Status == "Blocked")
                    {
                        errCardNumber.Text = "Cannot transfer funds using a blocked card.";
                        errCardNumber.Visible = true;
                        return;
                    }
                    if (matchedCard.Status == "Replaced" || matchedCard.IsReplacementPending || matchedCard.ReplacementPending)
                    {
                        errCardNumber.Text = "Cannot transfer funds using a replaced card or while replacement is pending.";
                        errCardNumber.Visible = true;
                        return;
                    }
                    if (matchedCard.Status != "Active")
                    {
                        errCardNumber.Text = $"Card is not active (Status: {matchedCard.Status}). Cannot transfer funds using this card.";
                        errCardNumber.Visible = true;
                        return;
                    }
                    if (matchedCard.ExpiryDate < DateTime.UtcNow.Date)
                    {
                        errCardExpiry.Text = "The specified card has expired.";
                        errCardExpiry.Visible = true;
                        return;
                    }
                }
            }

            // Populate Modal
            litModalFrom.Text = $"Card ending in {(cardNum.Length >= 4 ? cardNum.Substring(cardNum.Length - 4) : cardNum)}";
            litModalTo.Text = $"{toName} ({toAccNum})";
            litModalAmount.Text = $"\u20B9{amount:N2}";
            litModalRemarks.Text = string.IsNullOrEmpty(txtCardRemarks.Text.Trim()) ? "Card Transfer Payment" : txtCardRemarks.Text.Trim();
            litModalExpected.Text = $"\u20B9{amount:N2}";
            litModalType.Text = "Card Payment (PCI DSS)";

            pnlReviewModal.Visible = true;
        }
        #endregion

        #region Modal Actions (Cancel & Confirm Execute)
        protected void btnCancelReviewModal_Click(object sender, EventArgs e)
        {
            pnlReviewModal.Visible = false;
        }

        protected void btnConfirmExecuteTransfer_Click(object sender, EventArgs e)
        {
            pnlReviewModal.Visible = false;

            if (hfActiveTab.Value == "net-banking")
            {
                ExecuteNetBankingTransfer();
            }
            else
            {
                ExecuteCardTransfer();
            }
        }

        private void ExecuteNetBankingTransfer()
        {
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

                if (string.IsNullOrEmpty(toAccNum) || toAccNum != toAccConfirm || string.IsNullOrEmpty(destName))
                {
                    ShowErrorMessage("Please complete and verify recipient account information.");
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
            if (payeeType == "manual" && destName != searchResponse.Data.CustomerName)
            {
                ShowErrorMessage("Recipient name does not match verified account records. Transfer blocked.");
                return;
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
                pnlNetRecipientCard.Visible = false;
                InitializeTransferPage();
            }
            else
            {
                ShowErrorMessage(transferResponse.Message ?? "Failed to execute transfer. Please try again.");
            }
        }

        private void ExecuteCardTransfer()
        {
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

            string cardNumber = txtCardNumber.Text.Replace(" ", "").Trim();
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

                if (string.IsNullOrEmpty(toAccountNumber) || toAccountNumber != toAccountConfirm || string.IsNullOrEmpty(destName))
                {
                    ShowErrorMessage("Please complete and verify recipient account information.");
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
            if (cardPayeeType == "manual" && destName != searchResponse.Data.CustomerName)
            {
                ShowErrorMessage("Recipient name does not match verified account records. Transfer blocked.");
                return;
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
                pnlCardRecipientCard.Visible = false;
                InitializeTransferPage();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to process card payment transfer.");
            }
        }
        #endregion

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