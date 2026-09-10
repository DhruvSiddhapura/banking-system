using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class Cards : System.Web.UI.Page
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
                InitializeCardsPage();
            }
        }

        private void InitializeCardsPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string activeId = Session["ActiveAccountId"]?.ToString();

            // 1. SAFEGUARD GUARD GATES: Block FDs from accessing cards
            if (string.IsNullOrEmpty(activeId) || activeId.StartsWith("FD_"))
            {
                pnlCardsContent.Visible = false;
                pnlLockedWarning.Visible = true;
                return;
            }

            pnlCardsContent.Visible = true;
            pnlLockedWarning.Visible = false;

            LoadCardsList();
        }

        private void LoadCardsList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();

            // Fetch ALL cards for the customer
            var response = ApiClient.GetAsync<List<CardDisplayDto>>($"cards/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<CardDisplayItem>();
            bool hasCards = false;

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                hasCards = true;
                foreach (var c in response.Data)
                {
                    bool isSel = (c.CardId.ToString() == selectedCardIdStr);
                    displayList.Add(new CardDisplayItem
                    {
                        CardId = c.CardId,
                        CardNumberMasked = c.CardNumberMasked,
                        CardHolderName = c.CardHolderName,
                        ExpiryDate = c.ExpiryDate,
                        DailyLimit = c.DailyLimit ?? 5000m,
                        Status = c.Status,
                        IsSelected = isSel,
                        CardType = c.CardType == "Credit" ? "Credit Card" : "Debit Card",
                        CreditLimit = c.CreditLimit ?? 0m,
                        OutstandingBalance = c.OutstandingBalance,
                        BlockedBy = c.BlockedBy
                    });
                }

                if (string.IsNullOrEmpty(selectedCardIdStr))
                {
                    selectedCardIdStr = displayList[0].CardId.ToString();
                    Session["SelectedCardId"] = selectedCardIdStr;
                    displayList[0].IsSelected = true;
                }
            }

            pnlEmptyState.Visible = !hasCards;
            pnlCardsWorkspace.Visible = hasCards;

            if (hasCards)
            {
                rptCards.DataSource = displayList;
                rptCards.DataBind();

                // Bind Details & Controls for selected card
                var selected = displayList.FirstOrDefault(c => c.CardId.ToString() == selectedCardIdStr);
                if (selected != null)
                {
                    litSelCardNum.Text = selected.CardNumberMasked;
                    litSelCardType.Text = selected.CardType;
                    litSelLinkedAccount.Text = "ACC-CUSTOMER"; // Linked to customer portfolio
                    litSelCardHolder.Text = selected.CardHolderName;
                    litSelExpiry.Text = selected.ExpiryDate.ToString("MM/yy");
                    litSelStatus.Text = selected.Status;
                    litSelLimit.Text = $"\u20B9{selected.DailyLimit:N2}";

                    if (selected.CardType == "Credit Card")
                    {
                        phDebitDetailsOnly.Visible = false;
                        pnlCreditCardDetails.Visible = true;
                        pnlPayBillCenter.Visible = selected.Status == "Active";

                        litSelCreditLimit.Text = $"\u20B9{selected.CreditLimit:N2}";
                        litSelOutstanding.Text = $"\u20B9{selected.OutstandingBalance:N2}";
                        litSelAvailableCredit.Text = $"\u20B9{(selected.CreditLimit - selected.OutstandingBalance):N2}";
                        Session["SelectedCardOutstanding"] = selected.OutstandingBalance;

                        BindPayBillSourceDropdown();
                    }
                    else
                    {
                        phDebitDetailsOnly.Visible = true;
                        pnlCreditCardDetails.Visible = false;
                        pnlPayBillCenter.Visible = false;
                    }

                    if (selected.Status == "Active")
                    {
                        btnToggleBlock.Enabled = true;
                        btnToggleBlock.Text = "Block Card";
                        btnToggleBlock.CssClass = "btn-auth-submit";
                        btnToggleBlock.Style["background"] = "rgba(239, 68, 68, 0.1)";
                        btnToggleBlock.Style["color"] = "var(--accent-danger)";
                        btnToggleBlock.Style["border"] = "1px solid rgba(239, 68, 68, 0.2)";
                    }
                    else // Blocked
                    {
                        if (selected.BlockedBy == "Admin")
                        {
                            btnToggleBlock.Enabled = true;
                            btnToggleBlock.Text = "Request Unblock";
                            btnToggleBlock.CssClass = "btn-verify-custom";
                            btnToggleBlock.Style["background"] = "rgba(37, 99, 235, 0.1)";
                            btnToggleBlock.Style["color"] = "var(--accent-primary)";
                            btnToggleBlock.Style["border"] = "1px solid rgba(37, 99, 235, 0.2)";
                        }
                        else if (selected.BlockedBy == "AdminRequest")
                        {
                            btnToggleBlock.Enabled = false;
                            btnToggleBlock.Text = "Unblock Requested (Pending)";
                            btnToggleBlock.CssClass = "btn-verify-custom";
                            btnToggleBlock.Style["background"] = "rgba(156, 163, 175, 0.1)";
                            btnToggleBlock.Style["color"] = "rgba(156, 163, 175, 0.6)";
                            btnToggleBlock.Style["border"] = "1px solid rgba(156, 163, 175, 0.2)";
                        }
                        else // Blocked by User
                        {
                            btnToggleBlock.Enabled = true;
                            btnToggleBlock.Text = "Activate Card";
                            btnToggleBlock.CssClass = "btn-verify-custom";
                            btnToggleBlock.Style["background"] = "rgba(16, 185, 129, 0.1)";
                            btnToggleBlock.Style["color"] = "var(--accent-success)";
                            btnToggleBlock.Style["border"] = "1px solid rgba(16, 185, 129, 0.2)";
                        }
                    }
                }
            }

            // Always synchronize state dashboards
            UpdateStateDashboard(displayList);
        }

        private void UpdateStateDashboard(List<CardDisplayItem> cards)
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 1. Debit Card Center state check (max 3 virtual debit cards per account)
            int activeDebitCount = cards.Count(c => c.CardType == "Debit Card" && c.Status == "Active");
            pnlDebitCardCenter.Visible = (activeDebitCount < 3);

            // 2. Fetch Credit Facility info
            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            var ccAppRes = ApiClient.GetAsync<CreditCardApplicationDto>($"cards/credit-card/pending/{customerId}", token).GetAwaiter().GetResult();

            pnlCreditFacilityApplyTeaser.Visible = false;
            pnlCreditFacilityForm.Visible = false;
            pnlCreditFacilityReview.Visible = false;
            pnlCreditFacilityActive.Visible = false;
            pnlCCRequestControls.Visible = false;
            pnlCCRequestPending.Visible = false;
            pnlCCLimitReached.Visible = false;

            if (ViewState["ShowFacilityForm"] != null && (bool)ViewState["ShowFacilityForm"])
            {
                pnlCreditFacilityForm.Visible = true;
            }
            else if (facRes.Success && facRes.Data != null)
            {
                if (facRes.Data.Status == "Pending")
                {
                    pnlCreditFacilityReview.Visible = true;
                    litReviewLimit.Text = $"\u20B9{facRes.Data.TotalLimit:N2}";
                }
                else if (facRes.Data.Status == "Active")
                {
                    pnlCreditFacilityActive.Visible = true;
                    litHubTotalLimit.Text = $"\u20B9{facRes.Data.TotalLimit:N2}";
                    litHubAvailableLimit.Text = $"\u20B9{facRes.Data.AvailableLimit:N2}";
                    litHubOutstanding.Text = $"\u20B9{facRes.Data.OutstandingBalance:N2}";
                    Session["ActiveFacilityId"] = facRes.Data.FacilityId;

                    int activeCcCount = cards.Count(c => c.CardType == "Credit Card" && c.Status == "Active");

                    if (activeCcCount >= 5)
                    {
                        pnlCCLimitReached.Visible = true;
                    }
                    else if (ccAppRes.Success && ccAppRes.Data != null && ccAppRes.Data.Status == "Pending")
                    {
                        pnlCCRequestPending.Visible = true;
                    }
                    else
                    {
                        pnlCCRequestControls.Visible = true;
                    }
                }
                else // Rejected or others
                {
                    pnlCreditFacilityApplyTeaser.Visible = true;
                }
            }
            else
            {
                pnlCreditFacilityApplyTeaser.Visible = true;
            }
        }

        private void BindPayBillSourceDropdown()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlPayBillSource.Items.Clear();
            if (accountsRes.Success && accountsRes.Data != null)
            {
                foreach (var acc in accountsRes.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "FD")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Bal: ${acc.Balance:N2}";
                        ddlPayBillSource.Items.Add(new ListItem(text, acc.AccountId.ToString()));
                    }
                }
            }
        }

        protected void rptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectCard")
            {
                Session["SelectedCardId"] = e.CommandArgument.ToString();
                divRevealSection.Visible = false;
                divRevealedDetails.Visible = false;
                LoadCardsList();
            }
        }

        protected void btnToggleBlock_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr)) return;

            int cardId = Convert.ToInt32(selectedCardIdStr);
            string token = Session["Token"].ToString();

            var detailsRes = ApiClient.GetAsync<CardDetailsModel>($"cards/{cardId}", token).GetAwaiter().GetResult();
            if (detailsRes.Success && detailsRes.Data != null)
            {
                object payload;
                string successMsg;

                if (detailsRes.Data.Status == "Active")
                {
                    payload = new { Status = "Blocked", BlockedBy = "User" };
                    successMsg = "Card successfully blocked!";
                }
                else // Blocked
                {
                    if (detailsRes.Data.BlockedBy == "Admin")
                    {
                        payload = new { Status = "Blocked", BlockedBy = "AdminRequest" };
                        successMsg = "Unblock request submitted to the administrator.";
                    }
                    else
                    {
                        payload = new { Status = "Active", BlockedBy = (string)null };
                        successMsg = "Card successfully activated!";
                    }
                }

                var response = ApiClient.PutAsync<object, object>($"cards/{cardId}/status", payload, token).GetAwaiter().GetResult();
                if (response.Success)
                {
                    ShowSuccessMessage(successMsg);
                    LoadCardsList();
                }
                else
                {
                    ShowErrorMessage(response.Message ?? "Failed to update card status.");
                }
            }
        }

        protected void btnReplaceCard_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr)) return;

            int cardId = Convert.ToInt32(selectedCardIdStr);
            string token = Session["Token"].ToString();

            var payload = new { Status = "Replaced" };
            var response = ApiClient.PutAsync<object, object>($"cards/{cardId}/status", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Card replace request registered! A physical replacement card is being dispatched.");
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to initiate replacement.");
            }
        }

        protected void btnUpdatePin_Click(object sender, EventArgs e)
        {
            Page.Validate("PinGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr))
            {
                ShowErrorMessage("Please select a card from your card list first.");
                return;
            }

            string oldPin = txtOldPin.Text.Trim();
            string newPin = txtNewPin.Text.Trim();
            string confirmPin = txtConfirmPin.Text.Trim();

            if (string.IsNullOrEmpty(oldPin) || string.IsNullOrEmpty(newPin) || string.IsNullOrEmpty(confirmPin))
            {
                ShowErrorMessage("All PIN fields are required.");
                return;
            }

            if (newPin != confirmPin)
            {
                ShowErrorMessage("New PIN and confirmation PIN do not match.");
                return;
            }

            if (oldPin.Length != 4 || !oldPin.All(char.IsDigit) || newPin.Length != 4 || !newPin.All(char.IsDigit))
            {
                ShowErrorMessage("PIN codes must be exactly 4 digits.");
                return;
            }

            int cardId = Convert.ToInt32(selectedCardIdStr);
            string token = Session["Token"].ToString();

            var payload = new
            {
                OldPin = oldPin,
                NewPin = newPin
            };

            var response = ApiClient.PutAsync<object, object>($"cards/{cardId}/pin", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Access PIN updated successfully!");
                txtOldPin.Text = "";
                txtNewPin.Text = "";
                txtConfirmPin.Text = "";
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to update PIN. Please verify old PIN.");
            }
        }

        protected void btnPayBill_Click(object sender, EventArgs e)
        {
            Page.Validate("PayBillGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr))
            {
                ShowErrorMessage("Please select a credit card first.");
                return;
            }

            string sourceAccIdStr = ddlPayBillSource.SelectedValue;
            string amountStr = txtPayBillAmount.Text.Trim();

            if (string.IsNullOrEmpty(sourceAccIdStr))
            {
                ShowErrorMessage("Please select a source deposit account to pay the bill.");
                return;
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid positive payment amount.");
                return;
            }

            decimal outstanding = 0;
            if (Session["SelectedCardOutstanding"] != null)
            {
                outstanding = Convert.ToDecimal(Session["SelectedCardOutstanding"]);
            }
            if (amount > outstanding)
            {
                ShowErrorMessage($"Payment amount exceeds outstanding balance of \u20B9{outstanding:N2}.");
                return;
            }

            int cardId = Convert.ToInt32(selectedCardIdStr);
            int sourceAccountId = Convert.ToInt32(sourceAccIdStr);
            string token = Session["Token"].ToString();

            var payload = new
            {
                SourceAccountId = sourceAccountId,
                Amount = amount
            };

            var response = ApiClient.PostAsync<object, object>($"cards/{cardId}/pay-bill", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Credit Card bill paid successfully! Limit and outstanding balance updated.");
                txtPayBillAmount.Text = "";
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to process bill payment.");
            }
        }


        protected void btnIssueDebit_Click(object sender, EventArgs e)
        {
            Page.Validate("DebitIssueGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string holderName = txtDebitHolderName.Text.Trim();
            string pin = txtDebitPin.Text.Trim();

            if (string.IsNullOrEmpty(holderName))
            {
                ShowErrorMessage("Cardholder name is required.");
                return;
            }

            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
            {
                ShowErrorMessage("PIN must be exactly 4 digits.");
                return;
            }

            string activeIdStr = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeIdStr))
            {
                ShowErrorMessage("Please select an active account first.");
                return;
            }
            int activeAccountId = Convert.ToInt32(activeIdStr);

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                AccountId = activeAccountId,
                CustomerId = customerId,
                CardHolderName = holderName,
                Pin = pin,
                CardType = "Debit",
                DailyLimit = 5000.00m
            };

            var response = ApiClient.PostAsync<object, object>("cards/issue", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Virtual Debit Card generated instantly! Check the selector deck above.");
                txtDebitHolderName.Text = "";
                txtDebitPin.Text = "";
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to issue virtual debit card.");
                LoadCardsList();
            }
        }

        protected void btnShowFacilityForm_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ViewState["ShowFacilityForm"] = true;
            LoadCardsList();
        }

        protected void btnCancelFacility_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ViewState["ShowFacilityForm"] = false;
            LoadCardsList();
        }

        protected void btnSubmitFacility_Click(object sender, EventArgs e)
        {
            Page.Validate("FacilityGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string limitStr = txtFacilityLimit.Text.Trim();
            string employment = ddlFacilityEmployment.SelectedValue;
            string incomeStr = txtFacilityIncome.Text.Trim();
            string source = txtFacilitySource.Text.Trim();
            string purpose = txtFacilityPurpose.Text.Trim();

            if (string.IsNullOrEmpty(limitStr) || !decimal.TryParse(limitStr, out decimal limit) || limit <= 0)
            {
                ShowErrorMessage("Please enter a valid positive requested credit limit.");
                return;
            }

            if (limit > 500000m)
            {
                ShowErrorMessage("Maximum credit facility limit application is \u20B9500,000.00.");
                return;
            }

            if (string.IsNullOrEmpty(incomeStr) || !decimal.TryParse(incomeStr, out decimal income) || income <= 0)
            {
                ShowErrorMessage("Please enter a valid positive monthly income.");
                return;
            }

            if (string.IsNullOrEmpty(source))
            {
                ShowErrorMessage("Income source is required.");
                return;
            }

            if (string.IsNullOrEmpty(purpose))
            {
                ShowErrorMessage("Borrowing purpose is required.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                CustomerId = customerId,
                RequestedLimit = limit,
                Employment = employment,
                Income = income,
                SourceOfIncome = source,
                Purpose = purpose
            };

            var response = ApiClient.PostAsync<object, object>("cards/facility/apply", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Credit Facility application submitted successfully! Our underwriting team will review it.");
                ViewState["ShowFacilityForm"] = false;

                // Clear fields
                txtFacilityLimit.Text = "";
                txtFacilityIncome.Text = "";
                txtFacilitySource.Text = "";
                txtFacilityPurpose.Text = "";

                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to submit credit facility application.");
            }
        }

        protected void btnRequestCreditCard_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"cards/credit-card/apply?customerId={customerId}", new { }, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Credit Card request registered successfully! An administrator will issue the card.");
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to request Credit Card.");
            }
        }

        protected void lnkRevealDetails_Click(object sender, EventArgs e)
        {
            divRevealSection.Visible = !divRevealSection.Visible;
            divRevealedDetails.Visible = false;
            txtRevealPassword.Text = "";
            lblRevealError.Visible = false;
        }

        protected void btnVerifyReveal_Click(object sender, EventArgs e)
        {
            Page.Validate("RevealGroup");
            if (!Page.IsValid) return;

            lblRevealError.Visible = false;

            string password = txtRevealPassword.Text;
            if (string.IsNullOrEmpty(password))
            {
                lblRevealError.Visible = true;
                lblRevealError.Text = "Please enter password.";
                return;
            }

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr)) return;

            int cardId = Convert.ToInt32(selectedCardIdStr);
            string token = Session["Token"].ToString();

            var payload = new { PasswordConfirm = password };
            var response = ApiClient.PostAsync<object, RevealResponseDto>($"cards/{cardId}/reveal", payload, token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                divRevealSection.Visible = false;
                divRevealedDetails.Visible = true;

                // Response is: "4234-8912-3456-5678|CVV: 123"
                string rawData = response.Data.Data;
                var parts = rawData.Split('|');
                if (parts.Length == 2)
                {
                    litRevealedCardNo.Text = parts[0];
                    litRevealedCvv.Text = parts[1];
                }
                else
                {
                    litRevealedCardNo.Text = rawData;
                    litRevealedCvv.Text = "CVV: N/A";
                }
            }
            else
            {
                lblRevealError.Visible = true;
                lblRevealError.Text = response.Message ?? "Invalid credentials confirmation.";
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

    public class CreditFacilityDto
    {
        public int FacilityId { get; set; }
        public decimal TotalLimit { get; set; }
        public decimal AvailableLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public string Status { get; set; }
        public string RejectionReason { get; set; }
        public string Employment { get; set; }
        public decimal Income { get; set; }
        public string SourceOfIncome { get; set; }
        public string Purpose { get; set; }
    }

    public class CreditCardApplicationDto
    {
        public int ApplicationId { get; set; }
        public string Status { get; set; }
        public string RejectionReason { get; set; }
    }

    public class RevealResponseDto
    {
        public bool Success { get; set; }
        public string Data { get; set; }
    }

    public class CardDisplayDto
    {
        public int CardId { get; set; }
        public string CardNumberMasked { get; set; }
        public string CardHolderName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public decimal? DailyLimit { get; set; }
        public string Status { get; set; }
        public string CardType { get; set; }
        public decimal? CreditLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public string BlockedBy { get; set; }
    }

    public class CardDisplayItem
    {
        public int CardId { get; set; }
        public string CardNumberMasked { get; set; }
        public string CardHolderName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public decimal DailyLimit { get; set; }
        public string Status { get; set; }
        public string CardType { get; set; }
        public decimal CreditLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool IsSelected { get; set; }
        public string BlockedBy { get; set; }
    }

    public class CardDetailsModel
    {
        public int CardId { get; set; }
        public string Status { get; set; }
        public string BlockedBy { get; set; }
    }
}