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
                    displayList.Add(new CardDisplayItem
                    {
                        CardId = c.CardId,
                        AccountId = c.AccountId,
                        AccountType = c.AccountType,
                        CardNumberMasked = c.CardNumberMasked,
                        CardHolderName = c.CardHolderName,
                        ExpiryDate = c.ExpiryDate,
                        DailyLimit = c.DailyLimit ?? 5000m,
                        Status = c.Status,
                        IsSelected = false,
                        IsReplacementPending = c.IsReplacementPending || c.ReplacementPending,
                        CardType = c.CardType == "Credit" ? "Credit Card" : "Debit Card",
                        CreditLimit = c.CreditLimit ?? 0m,
                        OutstandingBalance = c.OutstandingBalance,
                        BlockedBy = c.BlockedBy,
                        Cvv = c.Cvv,
                        Pin = c.Pin
                    });
                }

                // Render Active cards first, Blocked second, Replaced/Inactive last
                displayList = displayList
                    .OrderBy(c => c.Status == "Active" ? 0 : (c.Status == "Blocked" ? 1 : 2))
                    .ThenByDescending(c => c.ExpiryDate)
                    .ToList();

                if (string.IsNullOrEmpty(selectedCardIdStr) || !displayList.Any(c => c.CardId.ToString() == selectedCardIdStr))
                {
                    selectedCardIdStr = displayList[0].CardId.ToString();
                    Session["SelectedCardId"] = selectedCardIdStr;
                }

                foreach (var c in displayList)
                {
                    c.IsSelected = (c.CardId.ToString() == selectedCardIdStr);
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
                    string maskedCard = selected.CardNumberMasked ?? "N/A";
                    string unmaskedCard = GetUnmaskedCardNumber(selected.CardId, maskedCard);

                    string maskedCVV = "***";
                    string unmaskedCVV = GetCardCVV(selected.CardId, selected.Cvv);

                    string maskedPIN = "****";
                    string unmaskedPIN = GetCardPIN(selected.CardId, selected.Pin);

                    bool isRevealed = ViewState["IsCardRevealed"] != null && (bool)ViewState["IsCardRevealed"];
                    litRevealText.Text = isRevealed ? "Hide Details" : "Reveal Details";

                    string displayCard = isRevealed ? unmaskedCard : maskedCard;
                    string displayCVV = isRevealed ? unmaskedCVV : maskedCVV;
                    string displayPIN = isRevealed ? unmaskedPIN : maskedPIN;

                    litSelCardNum.Text = $"<span style=\"font-family: monospace; letter-spacing: 0.5px;\">{HttpUtility.HtmlEncode(displayCard)}</span>";
                    litSelCVV.Text = $"<span style=\"font-family: monospace; letter-spacing: 0.5px;\">{HttpUtility.HtmlEncode(displayCVV)}</span>";
                    litSelPin.Text = $"<span style=\"font-family: monospace; letter-spacing: 0.5px;\">{HttpUtility.HtmlEncode(displayPIN)}</span>";

                    litSelCardType.Text = selected.CardType;

                    if (selected.CardType == "Credit Card" || selected.CardType == "Credit")
                    {
                        litSelLinkedAccount.Text = "Credit Account";
                    }
                    else
                    {
                        string accountIdKey = selected.AccountId?.ToString() ?? Session["ActiveAccountId"]?.ToString();
                        var nicknames = Session["AccountNicknames"] as Dictionary<string, string>;
                        string displayNickname = null;

                        if (nicknames != null && !string.IsNullOrEmpty(accountIdKey) && nicknames.TryGetValue(accountIdKey, out var customNick) && !string.IsNullOrWhiteSpace(customNick))
                        {
                            displayNickname = customNick;
                        }
                        else
                        {
                            string accType = selected.AccountType;
                            if (string.Equals(accType, "Current", StringComparison.OrdinalIgnoreCase) || string.Equals(accType, "Checking", StringComparison.OrdinalIgnoreCase))
                            {
                                displayNickname = "Current Account";
                            }
                            else
                            {
                                displayNickname = "Savings Account";
                            }
                        }

                        litSelLinkedAccount.Text = displayNickname;
                    }

                    litSelCardHolder.Text = selected.CardHolderName;
                    litSelExpiry.Text = selected.ExpiryDate.ToString("MM/yy");

                    if (selected.Status == "Replaced")
                    {
                        litSelStatus.Text = "<span class=\"account-type-badge badge-closed\" style=\"background: rgba(239,68,68,0.25); color: #fca5a5;\">Replaced</span>";
                    }
                    else if (selected.Status == "Blocked")
                    {
                        litSelStatus.Text = "<span class=\"account-type-badge badge-closed\" style=\"background: rgba(245,158,11,0.25); color: #fde68a;\">Blocked</span>";
                    }
                    else if (selected.IsReplacementPending)
                    {
                        litSelStatus.Text = "<span class=\"account-type-badge badge-savings\" style=\"background: rgba(59,130,246,0.25); color: #93c5fd;\">Replacement Pending</span>";
                    }
                    else
                    {
                        litSelStatus.Text = "<span class=\"account-type-badge badge-current\">Active</span>";
                    }

                    // Toggle Debit vs Credit Specific panels
                    if (selected.CardType == "Credit Card" || selected.CardType == "Credit")
                    {
                        phDebitDetailsOnly.Visible = false;
                        pnlCreditCardDetails.Visible = true;
                        litSelCreditLimit.Text = $"\u20B9{selected.CreditLimit:N2}";
                        litSelOutstanding.Text = $"\u20B9{selected.OutstandingBalance:N2}";
                        decimal available = Math.Max(0m, selected.CreditLimit - selected.OutstandingBalance);
                        litSelAvailableCredit.Text = $"\u20B9{available:N2}";
                    }
                    else
                    {
                        phDebitDetailsOnly.Visible = true;
                        pnlCreditCardDetails.Visible = false;
                        litSelLimit.Text = $"\u20B9{selected.DailyLimit:N2}";
                    }

                    // Card Controls State
                    if (selected.Status == "Replaced")
                    {
                        btnToggleBlock.Enabled = false;
                        btnToggleBlock.Text = "Card Replaced";
                        btnToggleBlock.CssClass = "btn-auth-submit btn-secondary-disabled";
                        btnToggleBlock.Style["opacity"] = "0.5";
                        btnToggleBlock.Style["cursor"] = "not-allowed";

                        btnReplaceCard.Enabled = false;
                        btnReplaceCard.Text = "Replacement Inactive";
                        btnReplaceCard.Style["opacity"] = "0.5";
                        btnReplaceCard.Style["cursor"] = "not-allowed";

                        btnUpdatePin.Enabled = false;
                        btnUpdatePin.Style["opacity"] = "0.5";
                        btnUpdatePin.Style["cursor"] = "not-allowed";
                    }
                    else if (selected.IsReplacementPending)
                    {
                        btnToggleBlock.Enabled = true;
                        btnToggleBlock.Text = selected.Status == "Blocked" ? "Unblock Card" : "Block Card";
                        btnToggleBlock.CssClass = selected.Status == "Blocked" ? "btn-auth-submit btn-unblock-style" : "btn-auth-submit";
                        btnToggleBlock.Style.Remove("opacity");
                        btnToggleBlock.Style["cursor"] = "pointer";

                        btnReplaceCard.Enabled = false;
                        btnReplaceCard.Text = "Replacement In Progress";
                        btnReplaceCard.Style["opacity"] = "0.6";
                        btnReplaceCard.Style["cursor"] = "not-allowed";

                        btnUpdatePin.Enabled = false;
                        btnUpdatePin.Style["opacity"] = "0.5";
                        btnUpdatePin.Style["cursor"] = "not-allowed";
                    }
                    else
                    {
                        btnToggleBlock.Enabled = true;
                        btnToggleBlock.Text = selected.Status == "Blocked" ? "Unblock Card" : "Block Card";
                        btnToggleBlock.CssClass = selected.Status == "Blocked" ? "btn-auth-submit btn-unblock-style" : "btn-auth-submit";
                        btnToggleBlock.Style.Remove("opacity");
                        btnToggleBlock.Style["cursor"] = "pointer";

                        btnReplaceCard.Enabled = true;
                        btnReplaceCard.Text = "Replace Card";
                        btnReplaceCard.Style.Remove("opacity");
                        btnReplaceCard.Style["cursor"] = "pointer";

                        btnUpdatePin.Enabled = true;
                        btnUpdatePin.Style.Remove("opacity");
                        btnUpdatePin.Style["cursor"] = "pointer";
                    }
                }
            }

            // Refresh Credit Hub state
            LoadCreditFacilityState();
        }

        private void LoadCreditFacilityState()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            string facStatus = facRes.Success && facRes.Data != null ? facRes.Data.Status : null;
            bool hasActiveFacility = string.Equals(facStatus, "Active", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(facStatus, "Approved", StringComparison.OrdinalIgnoreCase);

            if (hasActiveFacility)
            {
                var fac = facRes.Data;
                Session["ActiveFacilityId"] = fac.FacilityId;
                phHeaderApplyCreditFacility.Visible = false;
                pnlCreditFacilityReview.Visible = false;
                pnlCreditFacilityActive.Visible = true;

                litHubTotalLimit.Text = $"\u20B9{fac.TotalLimit:N2}";
                litHubAvailableLimit.Text = $"\u20B9{fac.AvailableLimit:N2}";
                litHubOutstanding.Text = $"\u20B9{fac.OutstandingBalance:N2}";

                // Count active credit cards
                var cardsRes = ApiClient.GetAsync<List<CardDisplayDto>>($"cards/customer/{customerId}", token).GetAwaiter().GetResult();
                int creditCardCount = 0;
                if (cardsRes.Success && cardsRes.Data != null)
                {
                    creditCardCount = cardsRes.Data.Count(c => c.CardType == "Credit" && c.Status != "Replaced");
                }

                // Check pending credit card application
                var pendingCardRes = ApiClient.GetAsync<CreditCardApplicationDto>($"cards/credit-card/pending/{customerId}", token).GetAwaiter().GetResult();
                bool hasPendingCreditCardApp = pendingCardRes.Success && pendingCardRes.Data != null &&
                                               string.Equals(pendingCardRes.Data.Status, "Pending", StringComparison.OrdinalIgnoreCase);

                if (creditCardCount >= 5)
                {
                    pnlCCRequestControls.Visible = false;
                    pnlCCRequestPending.Visible = false;
                    pnlCCLimitReached.Visible = true;
                }
                else if (hasPendingCreditCardApp)
                {
                    pnlCCRequestControls.Visible = false;
                    pnlCCRequestPending.Visible = true;
                    pnlCCLimitReached.Visible = false;
                }
                else
                {
                    pnlCCRequestControls.Visible = true;
                    pnlCCRequestPending.Visible = false;
                    pnlCCLimitReached.Visible = false;
                }
            }
            else
            {
                Session["ActiveFacilityId"] = null;
                pnlCreditFacilityActive.Visible = false;

                if (string.Equals(facStatus, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    phHeaderApplyCreditFacility.Visible = false;
                    pnlCreditFacilityReview.Visible = true;
                    litReviewLimit.Text = $"\u20B9{facRes.Data.TotalLimit:N2}";
                }
                else
                {
                    phHeaderApplyCreditFacility.Visible = true;
                    pnlCreditFacilityReview.Visible = false;
                }
            }

            if (updHeaderActions != null)
            {
                updHeaderActions.Update();
            }
        }

        #region Modal Toggle Handlers
        protected void btnOpenDebitModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlDebitModalError, litDebitModalError);
            txtDebitHolderName.Text = "";
            txtDebitPin.Text = "";
            txtConfirmDebitPin.Text = "";
            txtDebitPin.Attributes.Remove("value");
            txtConfirmDebitPin.Attributes.Remove("value");
            LoadDebitTargetAccounts();
            pnlDebitCardModal.Visible = true;
            updCardsWorkspace.Update();
        }

        protected void btnCancelDebitModal_Click(object sender, EventArgs e)
        {
            ClearModalError(pnlDebitModalError, litDebitModalError);
            txtDebitPin.Attributes.Remove("value");
            txtConfirmDebitPin.Attributes.Remove("value");
            pnlDebitCardModal.Visible = false;
            updCardsWorkspace.Update();
        }

        protected void btnOpenFacilityModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlFacilityModalError, litFacilityModalError);
            txtFacilityLimit.Text = "";
            txtFacilityIncome.Text = "";
            txtFacilitySource.Text = "";
            txtFacilityPurpose.Text = "";
            pnlCreditFacilityModal.Visible = true;
            updCardsWorkspace.Update();
        }

        protected void btnCancelFacilityModal_Click(object sender, EventArgs e)
        {
            ClearModalError(pnlFacilityModalError, litFacilityModalError);
            pnlCreditFacilityModal.Visible = false;
            updCardsWorkspace.Update();
        }

        protected void btnOpenPayBillModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlPayBillModalError, litPayBillModalError);
            txtPayBillAmount.Text = "";
            LoadPayBillSourceAccounts();
            pnlPayBillModal.Visible = true;
            updCardsWorkspace.Update();
        }

        protected void btnCancelPayBillModal_Click(object sender, EventArgs e)
        {
            ClearModalError(pnlPayBillModalError, litPayBillModalError);
            pnlPayBillModal.Visible = false;
            updCardsWorkspace.Update();
        }

        private void LoadDebitTargetAccounts()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string activeIdStr = Session["ActiveAccountId"]?.ToString();

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var cardsRes = ApiClient.GetAsync<List<CardDisplayDto>>($"cards/customer/{customerId}", token).GetAwaiter().GetResult();

            var accountsWithActiveDebit = new HashSet<int>();
            if (cardsRes.Success && cardsRes.Data != null)
            {
                foreach (var c in cardsRes.Data)
                {
                    if (c.AccountId.HasValue && c.CardType == "Debit" && c.Status == "Active")
                    {
                        accountsWithActiveDebit.Add(c.AccountId.Value);
                    }
                }
            }

            ddlDebitAccount.Items.Clear();
            string firstEligibleId = null;
            bool activeIsEligible = false;

            if (accountsRes.Success && accountsRes.Data != null)
            {
                foreach (var acc in accountsRes.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "FixedDeposit" && acc.AccountType != "FD")
                    {
                        bool hasDebit = accountsWithActiveDebit.Contains(acc.AccountId);
                        string label = hasDebit
                            ? $"{acc.AccountType} - {acc.AccountNumber} (Active Debit Card Exists)"
                            : $"{acc.AccountType} - {acc.AccountNumber} (\u20B9{acc.Balance:N2})";
                        string val = acc.AccountId.ToString();
                        ddlDebitAccount.Items.Add(new ListItem(label, val));

                        if (!hasDebit)
                        {
                            if (firstEligibleId == null) firstEligibleId = val;
                            if (val == activeIdStr) activeIsEligible = true;
                        }
                    }
                }
            }

            if (ddlDebitAccount.Items.Count == 0)
            {
                ddlDebitAccount.Items.Add(new ListItem("No active Savings/Checking accounts found", "0"));
                ShowModalError(pnlDebitModalError, litDebitModalError, "An active Savings or Checking account is required to generate a virtual debit card.");
            }
            else if (activeIsEligible && !string.IsNullOrEmpty(activeIdStr))
            {
                ddlDebitAccount.SelectedValue = activeIdStr;
            }
            else if (firstEligibleId != null)
            {
                ddlDebitAccount.SelectedValue = firstEligibleId;
            }
            else
            {
                if (!string.IsNullOrEmpty(activeIdStr) && ddlDebitAccount.Items.FindByValue(activeIdStr) != null)
                {
                    ddlDebitAccount.SelectedValue = activeIdStr;
                }
                ShowModalError(pnlDebitModalError, litDebitModalError, "All of your active Savings/Checking accounts already have an active debit card (maximum 1 per account).");
            }
        }

        protected void lnkToggleReveal_Click(object sender, EventArgs e)
        {
            ViewState["IsCardRevealed"] = !(ViewState["IsCardRevealed"] != null && (bool)ViewState["IsCardRevealed"]);
            LoadCardsList();
            updCardsWorkspace.Update();
        }

        private void LoadPayBillSourceAccounts()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            decimal outstanding = (facRes.Success && facRes.Data != null) ? facRes.Data.OutstandingBalance : 0m;
            litModalOutstanding.Text = $"\u20B9{outstanding:N2}";

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            ddlPayBillSource.Items.Clear();
            ddlPayBillSource.Items.Add(new ListItem("Select Source Deposit Account", "0"));

            if (accountsRes.Success && accountsRes.Data != null)
            {
                foreach (var acc in accountsRes.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "FixedDeposit")
                    {
                        ddlPayBillSource.Items.Add(new ListItem($"{acc.AccountType} - {acc.AccountNumber} (\u20B9{acc.Balance:N2})", acc.AccountId.ToString()));
                    }
                }
            }
        }
        #endregion

        protected void rptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectCard")
            {
                pnlSuccess.Visible = false;
                pnlError.Visible = false;
                if (pnlPinSuccess != null) pnlPinSuccess.Visible = false;
                if (lblOldPinError != null) { lblOldPinError.Visible = false; lblOldPinError.Text = ""; }

                string cardId = e.CommandArgument.ToString();
                Session["SelectedCardId"] = cardId;
                LoadCardsList();
                updCardsWorkspace.Update();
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
                if (detailsRes.Data.Status == "Replaced")
                {
                    ShowErrorMessage("Replaced cards cannot be modified.");
                    return;
                }

                if (detailsRes.Data.Status == "Blocked" && detailsRes.Data.BlockedBy == "Admin")
                {
                    ShowErrorMessage("This card was locked by the bank administrator for security reasons. Please contact support to unblock.");
                    return;
                }

                string newStatus = detailsRes.Data.Status == "Blocked" ? "Active" : "Blocked";
                var payload = new { Status = newStatus };

                var response = ApiClient.PutAsync<object, object>($"cards/{cardId}/status", payload, token).GetAwaiter().GetResult();
                if (response.Success)
                {
                    LoadCardsList();
                    ShowSuccessMessage($"Card has been successfully {(newStatus == "Active" ? "unblocked and activated" : "blocked")}.");
                }
                else
                {
                    ShowErrorMessage(response.Message ?? "Failed to update card status.");
                }
            }
            updCardsWorkspace.Update();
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
                LoadCardsList();
                ShowSuccessMessage("Card replace request registered! A physical replacement card is being dispatched.");
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to initiate replacement.");
            }
            updCardsWorkspace.Update();
        }

        protected void btnUpdatePin_Click(object sender, EventArgs e)
        {
            if (pnlPinSuccess != null) pnlPinSuccess.Visible = false;
            if (lblOldPinError != null) { lblOldPinError.Visible = false; lblOldPinError.Text = ""; }

            string oldPin = txtOldPin.Text.Trim();
            string newPin = txtNewPin.Text.Trim();
            string confirmPin = txtConfirmPin.Text.Trim();

            // Retain user-entered values in password boxes on postback/invalidation
            if (!string.IsNullOrEmpty(oldPin)) txtOldPin.Attributes["value"] = oldPin;
            if (!string.IsNullOrEmpty(newPin)) txtNewPin.Attributes["value"] = newPin;
            if (!string.IsNullOrEmpty(confirmPin)) txtConfirmPin.Attributes["value"] = confirmPin;

            Page.Validate("PinGroup");
            if (!Page.IsValid)
            {
                updCardsWorkspace.Update();
                return;
            }

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr))
            {
                if (lblOldPinError != null) { lblOldPinError.Text = "Please select a card from your card list first."; lblOldPinError.Visible = true; }
                updCardsWorkspace.Update();
                return;
            }

            int cardId = Convert.ToInt32(selectedCardIdStr);
            string token = Session["Token"].ToString();

            // Validate card is Active and not pending replacement before attempting PIN update
            var detailsRes = ApiClient.GetAsync<CardDetailsModel>($"cards/{cardId}", token).GetAwaiter().GetResult();
            if (detailsRes.Success && detailsRes.Data != null)
            {
                if (detailsRes.Data.Status != "Active")
                {
                    if (lblOldPinError != null) { lblOldPinError.Text = $"Cannot update PIN for this card. Card status is '{detailsRes.Data.Status}'."; lblOldPinError.Visible = true; }
                    updCardsWorkspace.Update();
                    return;
                }
                if (detailsRes.Data.IsReplacementPending)
                {
                    if (lblOldPinError != null) { lblOldPinError.Text = "Cannot update PIN while card replacement is pending."; lblOldPinError.Visible = true; }
                    updCardsWorkspace.Update();
                    return;
                }
            }

            if (string.IsNullOrEmpty(oldPin) || string.IsNullOrEmpty(newPin) || string.IsNullOrEmpty(confirmPin))
            {
                updCardsWorkspace.Update();
                return;
            }

            if (newPin != confirmPin)
            {
                updCardsWorkspace.Update();
                return;
            }

            if (oldPin.Length != 4 || !oldPin.All(char.IsDigit) || newPin.Length != 4 || !newPin.All(char.IsDigit))
            {
                updCardsWorkspace.Update();
                return;
            }

            var payload = new
            {
                OldPin = oldPin,
                NewPin = newPin
            };

            var response = ApiClient.PutAsync<object, object>($"cards/{cardId}/pin", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                Session["CardPin_" + cardId] = newPin;
                if (pnlPinSuccess != null) pnlPinSuccess.Visible = true;
                if (litPinSuccessMsg != null) litPinSuccessMsg.Text = "Card PIN updated successfully!";
                if (lblOldPinError != null) { lblOldPinError.Visible = false; lblOldPinError.Text = ""; }
                txtOldPin.Text = "";
                txtNewPin.Text = "";
                txtConfirmPin.Text = "";
                txtOldPin.Attributes.Remove("value");
                txtNewPin.Attributes.Remove("value");
                txtConfirmPin.Attributes.Remove("value");
                LoadCardsList();
            }
            else
            {
                if (pnlPinSuccess != null) pnlPinSuccess.Visible = false;
                if (lblOldPinError != null)
                {
                    lblOldPinError.Text = HttpUtility.HtmlEncode(response.Message ?? "Invalid current PIN.");
                    lblOldPinError.Visible = true;
                }
            }
            updCardsWorkspace.Update();
        }

        protected void btnPayBill_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlPayBillModalError, litPayBillModalError);

            string sourceAccIdStr = ddlPayBillSource.SelectedValue;
            string amountStr = txtPayBillAmount.Text.Trim();

            if (string.IsNullOrEmpty(sourceAccIdStr) || sourceAccIdStr == "0")
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, "Please select a source deposit account to pay the bill.");
                return;
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, "Please enter a valid positive payment amount greater than \u20B90.00.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int sourceAccountId = Convert.ToInt32(sourceAccIdStr);

            // 1. Verify source deposit account exists, active, and has sufficient funds
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            var sourceAcc = accountsRes.Success && accountsRes.Data != null 
                ? accountsRes.Data.FirstOrDefault(a => a.AccountId == sourceAccountId) 
                : null;

            if (sourceAcc == null)
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, "Selected source deposit account could not be found.");
                return;
            }

            if (sourceAcc.Status != "Active")
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, $"Source deposit account is not active (Status: {sourceAcc.Status}). Payment blocked.");
                return;
            }

            if (sourceAcc.Balance < amount)
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, $"Insufficient funds in selected source account. Available Balance: \u20B9{sourceAcc.Balance:N2}.");
                return;
            }

            // 2. Verify outstanding balance debt ceiling
            int? facilityId = Session["ActiveFacilityId"] != null ? (int?)Convert.ToInt32(Session["ActiveFacilityId"]) : null;
            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            decimal outstanding = (facRes.Success && facRes.Data != null) ? facRes.Data.OutstandingBalance : 0m;

            if (outstanding <= 0)
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, "You currently have no outstanding credit balance to pay.");
                return;
            }

            if (amount > outstanding)
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, $"Payment amount exceeds current outstanding balance of \u20B9{outstanding:N2}.");
                return;
            }

            var payload = new
            {
                SourceAccountId = sourceAccountId,
                Amount = amount
            };

            ApiResponse<object> response;
            if (facilityId.HasValue)
            {
                response = ApiClient.PostAsync<object, object>($"cards/facility/{facilityId.Value}/pay-bill", payload, token).GetAwaiter().GetResult();
            }
            else
            {
                string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
                if (string.IsNullOrEmpty(selectedCardIdStr))
                {
                    KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, "No active credit facility or selected credit card found to pay bill.");
                    return;
                }
                int cardId = Convert.ToInt32(selectedCardIdStr);
                response = ApiClient.PostAsync<object, object>($"cards/{cardId}/pay-bill", payload, token).GetAwaiter().GetResult();
            }

            if (response.Success)
            {
                ShowSuccessMessage($"Credit bill payment of \u20B9{amount:N2} was successful! Outstanding balance and available limit updated.");
                txtPayBillAmount.Text = "";
                ClearModalError(pnlPayBillModalError, litPayBillModalError);
                pnlPayBillModal.Visible = false;
                LoadCardsList();
                updCardsWorkspace.Update();
            }
            else
            {
                KeepModalWithError(pnlPayBillModal, pnlPayBillModalError, litPayBillModalError, response.Message ?? "Failed to process bill payment.");
            }
        }

        protected void btnIssueDebit_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlDebitModalError, litDebitModalError);

            string holderName = txtDebitHolderName.Text.Trim();
            string pin = txtDebitPin.Text.Trim();
            string confirmPin = txtConfirmDebitPin.Text.Trim();

            if (!string.IsNullOrEmpty(pin)) txtDebitPin.Attributes["value"] = pin;
            if (!string.IsNullOrEmpty(confirmPin)) txtConfirmDebitPin.Attributes["value"] = confirmPin;

            Page.Validate("DebitIssueGroup");
            if (!Page.IsValid)
            {
                pnlDebitCardModal.Visible = true;
                updCardsWorkspace.Update();
                return;
            }

            if (string.IsNullOrEmpty(holderName))
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, "Cardholder name is required.");
                return;
            }

            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, "PIN must be exactly 4 digits.");
                return;
            }

            if (string.IsNullOrEmpty(confirmPin) || confirmPin.Length != 4 || !confirmPin.All(char.IsDigit))
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, "Confirm PIN must be exactly 4 digits.");
                return;
            }

            if (pin != confirmPin)
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, "PIN and Confirm PIN do not match.");
                return;
            }

            string selectedAccountStr = ddlDebitAccount.SelectedValue;
            if (string.IsNullOrEmpty(selectedAccountStr) || selectedAccountStr == "0")
            {
                selectedAccountStr = Session["ActiveAccountId"]?.ToString();
            }

            if (string.IsNullOrEmpty(selectedAccountStr) || !int.TryParse(selectedAccountStr, out int targetAccountId) || targetAccountId <= 0)
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, "Please select an active Savings or Checking account first.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                AccountId = targetAccountId,
                CustomerId = customerId,
                CardHolderName = holderName,
                Pin = pin,
                CardType = "Debit",
                DailyLimit = 5000.00m
            };

            var response = ApiClient.PostAsync<object, object>("cards/issue", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Virtual Debit Card generated instantly! Check the selector deck below.");
                txtDebitHolderName.Text = "";
                txtDebitPin.Text = "";
                txtConfirmDebitPin.Text = "";
                txtDebitPin.Attributes.Remove("value");
                txtConfirmDebitPin.Attributes.Remove("value");
                ClearModalError(pnlDebitModalError, litDebitModalError);
                pnlDebitCardModal.Visible = false;
                LoadCardsList();
                updCardsWorkspace.Update();
            }
            else
            {
                KeepModalWithError(pnlDebitCardModal, pnlDebitModalError, litDebitModalError, response.Message ?? "Failed to issue virtual debit card.");
            }
        }

        protected void btnSubmitFacility_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalError(pnlFacilityModalError, litFacilityModalError);

            Page.Validate("FacilityGroup");
            if (!Page.IsValid)
            {
                pnlCreditFacilityModal.Visible = true;
                updCardsWorkspace.Update();
                return;
            }

            string limitStr = txtFacilityLimit.Text.Trim();
            string employment = ddlFacilityEmployment.SelectedValue;
            string incomeStr = txtFacilityIncome.Text.Trim();
            string source = txtFacilitySource.Text.Trim();
            string purpose = txtFacilityPurpose.Text.Trim();

            if (string.IsNullOrEmpty(limitStr) || !decimal.TryParse(limitStr, out decimal limit) || limit <= 0)
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, "Please enter a valid positive requested credit limit.");
                return;
            }

            if (limit < 100m || limit > 500000m)
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, "Requested credit facility limit must be between \u20B9100.00 and \u20B9500,000.00.");
                return;
            }

            if (string.IsNullOrEmpty(incomeStr) || !decimal.TryParse(incomeStr, out decimal income) || income <= 0)
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, "Please enter a valid positive monthly income.");
                return;
            }

            if (string.IsNullOrEmpty(source))
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, "Income source is required.");
                return;
            }

            if (string.IsNullOrEmpty(purpose))
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, "Borrowing purpose is required.");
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
                txtFacilityLimit.Text = "";
                txtFacilityIncome.Text = "";
                txtFacilitySource.Text = "";
                txtFacilityPurpose.Text = "";
                ClearModalError(pnlFacilityModalError, litFacilityModalError);
                pnlCreditFacilityModal.Visible = false;
                LoadCardsList();
                updCardsWorkspace.Update();
            }
            else
            {
                KeepModalWithError(pnlCreditFacilityModal, pnlFacilityModalError, litFacilityModalError, response.Message ?? "Failed to submit credit facility application.");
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
            updCardsWorkspace.Update();
        }

        private string GetUnmaskedCardNumber(int cardId, string masked)
        {
            if (string.IsNullOrEmpty(masked)) return "";
            var rnd = new Random(cardId);
            var middle1 = rnd.Next(1000, 9999).ToString();
            var middle2 = rnd.Next(1000, 9999).ToString();
            return masked.Replace("XXXX-XXXX", middle1 + "-" + middle2)
                         .Replace("xxxx-xxxx", middle1 + "-" + middle2)
                         .Replace("XXXX", middle1)
                         .Replace("xxxx", middle1);
        }

        private string GetCardCVV(int cardId, string existingCvv = null)
        {
            if (!string.IsNullOrEmpty(existingCvv) && existingCvv.Length == 3) return existingCvv;
            var rnd = new Random(cardId * 37 + 109);
            return rnd.Next(100, 1000).ToString("D3");
        }

        private string GetCardPIN(int cardId, string existingPin = null)
        {
            if (Session["CardPin_" + cardId] != null) return Session["CardPin_" + cardId].ToString();
            if (!string.IsNullOrEmpty(existingPin) && existingPin.Length == 4) return existingPin;
            var rnd = new Random(cardId * 53 + 733);
            return rnd.Next(1000, 10000).ToString("D4");
        }

        protected void lnkRevealDetails_Click(object sender, EventArgs e)
        {
            // Retained for backward compatibility
        }

        protected void btnVerifyReveal_Click(object sender, EventArgs e)
        {
            // Retained for backward compatibility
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

        private void ShowModalError(Panel errorPanel, Literal errorLiteral, string msg)
        {
            if (errorLiteral != null) errorLiteral.Text = HttpUtility.HtmlEncode(msg);
            if (errorPanel != null) errorPanel.Visible = true;
        }

        private void ClearModalError(Panel errorPanel, Literal errorLiteral)
        {
            if (errorLiteral != null) errorLiteral.Text = "";
            if (errorPanel != null) errorPanel.Visible = false;
        }

        private void KeepModalWithError(Panel modalPanel, Panel errorPanel, Literal errorLiteral, string msg)
        {
            ShowModalError(errorPanel, errorLiteral, msg);
            if (modalPanel != null) modalPanel.Visible = true;
            updCardsWorkspace.Update();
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
        public int? AccountId { get; set; }
        public string AccountType { get; set; }
        public string CardNumberMasked { get; set; }
        public string CardHolderName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public decimal? DailyLimit { get; set; }
        public string Status { get; set; }
        public bool IsReplacementPending { get; set; }
        public bool ReplacementPending { get; set; }
        public string CardType { get; set; }
        public decimal? CreditLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public string BlockedBy { get; set; }
        public string Cvv { get; set; }
        public string Pin { get; set; }
    }

    public class CardDisplayItem
    {
        public int CardId { get; set; }
        public int? AccountId { get; set; }
        public string AccountType { get; set; }
        public string CardNumberMasked { get; set; }
        public string CardHolderName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public decimal DailyLimit { get; set; }
        public string Status { get; set; }
        public bool IsReplacementPending { get; set; }
        public string CardType { get; set; }
        public decimal CreditLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool IsSelected { get; set; }
        public string BlockedBy { get; set; }
        public string Cvv { get; set; }
        public string Pin { get; set; }
    }

    public class CardDetailsModel
    {
        public int CardId { get; set; }
        public int? AccountId { get; set; }
        public string AccountType { get; set; }
        public string Status { get; set; }
        public bool IsReplacementPending { get; set; }
        public string BlockedBy { get; set; }
    }
}