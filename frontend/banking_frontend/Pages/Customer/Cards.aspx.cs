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

                    litSelCardNum.Text = $@"<span style=""display: inline-flex; align-items: center; gap: 8px;"">
    <span id=""lblDisplayCardNumber"" class=""maskable-number"" style=""font-family: monospace; letter-spacing: 0.5px;"">{HttpUtility.HtmlEncode(maskedCard)}</span>
    <button type=""button"" class=""btn-reveal-hold"" 
        data-target=""lblDisplayCardNumber""
        data-masked=""{HttpUtility.HtmlEncode(maskedCard)}"" 
        data-unmasked=""{HttpUtility.HtmlEncode(unmaskedCard)}"" 
        title=""Click and hold to reveal card number"">
        <i class=""fa-solid fa-eye""></i> <span class=""reveal-text"">Reveal</span>
    </button>
</span>";

                    litSelCVV.Text = $@"<span style=""display: inline-flex; align-items: center; gap: 8px;"">
    <span id=""lblDisplayCVV"" class=""maskable-number"" style=""font-family: monospace; letter-spacing: 0.5px;"">{HttpUtility.HtmlEncode(maskedCVV)}</span>
    <button type=""button"" class=""btn-reveal-hold"" 
        data-target=""lblDisplayCVV""
        data-masked=""{HttpUtility.HtmlEncode(maskedCVV)}"" 
        data-unmasked=""{HttpUtility.HtmlEncode(unmaskedCVV)}"" 
        title=""Click and hold to reveal CVV"">
        <i class=""fa-solid fa-eye""></i> <span class=""reveal-text"">Reveal</span>
    </button>
</span>";

                    litSelPin.Text = $@"<span style=""display: inline-flex; align-items: center; gap: 8px;"">
    <span id=""lblDisplayPin"" class=""maskable-number"" style=""font-family: monospace; letter-spacing: 0.5px;"">{HttpUtility.HtmlEncode(maskedPIN)}</span>
    <button type=""button"" class=""btn-reveal-hold"" 
        data-target=""lblDisplayPin""
        data-masked=""{HttpUtility.HtmlEncode(maskedPIN)}"" 
        data-unmasked=""{HttpUtility.HtmlEncode(unmaskedPIN)}"" 
        title=""Click and hold to reveal PIN"">
        <i class=""fa-solid fa-eye""></i> <span class=""reveal-text"">Reveal</span>
    </button>
</span>";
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
                    litSelStatus.Text = selected.Status;
                    litSelLimit.Text = $"\u20B9{selected.DailyLimit:N2}";

                    if (selected.CardType == "Credit Card")
                    {
                        phDebitDetailsOnly.Visible = false;
                        pnlCreditCardDetails.Visible = true;

                        litSelCreditLimit.Text = $"\u20B9{selected.CreditLimit:N2}";
                        litSelOutstanding.Text = $"\u20B9{selected.OutstandingBalance:N2}";
                        litSelAvailableCredit.Text = $"\u20B9{(selected.CreditLimit - selected.OutstandingBalance):N2}";
                        Session["SelectedCardOutstanding"] = selected.OutstandingBalance;
                    }
                    else
                    {
                        phDebitDetailsOnly.Visible = true;
                        pnlCreditCardDetails.Visible = false;
                    }

                    if (selected.Status == "Active")
                    {
                        btnToggleBlock.Enabled = true;
                        btnToggleBlock.Text = "Block Card";
                        btnToggleBlock.CssClass = "btn-auth-submit";
                        btnToggleBlock.Style["background"] = "rgba(239, 68, 68, 0.1)";
                        btnToggleBlock.Style["color"] = "var(--accent-danger)";
                        btnToggleBlock.Style["border"] = "1px solid rgba(239, 68, 68, 0.2)";

                        if (selected.IsReplacementPending)
                        {
                            btnReplaceCard.Enabled = false;
                            btnReplaceCard.Text = "Replacement Requested (Pending)";
                            btnReplaceCard.CssClass = "btn-verify-custom";
                            btnReplaceCard.Style["background"] = "rgba(156, 163, 175, 0.1)";
                            btnReplaceCard.Style["color"] = "rgba(156, 163, 175, 0.6)";
                            btnReplaceCard.Style["border"] = "1px solid rgba(156, 163, 175, 0.2)";

                            txtOldPin.Enabled = false;
                            txtNewPin.Enabled = false;
                            txtConfirmPin.Enabled = false;
                            btnUpdatePin.Enabled = false;
                            btnUpdatePin.CssClass = "btn-auth-submit";
                            btnUpdatePin.Style["opacity"] = "0.5";
                            btnUpdatePin.Style["cursor"] = "not-allowed";
                            btnUpdatePin.Text = "PIN Update Disabled (Replacement Pending)";
                        }
                        else
                        {
                            btnReplaceCard.Enabled = true;
                            btnReplaceCard.Text = "Replace Card";
                            btnReplaceCard.CssClass = "btn-auth-submit";
                            btnReplaceCard.Style["background"] = "rgba(245, 158, 11, 0.1)";
                            btnReplaceCard.Style["color"] = "var(--accent-warning)";
                            btnReplaceCard.Style["border"] = "1px solid rgba(245, 158, 11, 0.2)";

                            txtOldPin.Enabled = true;
                            txtNewPin.Enabled = true;
                            txtConfirmPin.Enabled = true;
                            btnUpdatePin.Enabled = true;
                            btnUpdatePin.CssClass = "btn-auth-submit";
                            btnUpdatePin.Style["opacity"] = "1";
                            btnUpdatePin.Style["cursor"] = "pointer";
                            btnUpdatePin.Text = "Update Card PIN";
                        }
                    }
                    else if (selected.Status == "Replaced")
                    {
                        btnToggleBlock.Enabled = false;
                        btnToggleBlock.Text = "Card Replaced";
                        btnToggleBlock.CssClass = "btn-verify-custom";
                        btnToggleBlock.Style["background"] = "rgba(156, 163, 175, 0.1)";
                        btnToggleBlock.Style["color"] = "rgba(156, 163, 175, 0.6)";
                        btnToggleBlock.Style["border"] = "1px solid rgba(156, 163, 175, 0.2)";

                        btnReplaceCard.Enabled = false;
                        btnReplaceCard.Text = "Card Replaced";
                        btnReplaceCard.CssClass = "btn-verify-custom";
                        btnReplaceCard.Style["background"] = "rgba(156, 163, 175, 0.1)";
                        btnReplaceCard.Style["color"] = "rgba(156, 163, 175, 0.6)";
                        btnReplaceCard.Style["border"] = "1px solid rgba(156, 163, 175, 0.2)";

                        txtOldPin.Enabled = false;
                        txtNewPin.Enabled = false;
                        txtConfirmPin.Enabled = false;
                        btnUpdatePin.Enabled = false;
                        btnUpdatePin.CssClass = "btn-auth-submit";
                        btnUpdatePin.Style["opacity"] = "0.5";
                        btnUpdatePin.Style["cursor"] = "not-allowed";
                        btnUpdatePin.Text = "PIN Update Disabled (Card Replaced)";
                    }
                    else // Blocked
                    {
                        btnReplaceCard.Enabled = true;
                        btnReplaceCard.Text = "Replace Card";
                        btnReplaceCard.CssClass = "btn-auth-submit";
                        btnReplaceCard.Style["background"] = "rgba(245, 158, 11, 0.1)";
                        btnReplaceCard.Style["color"] = "var(--accent-warning)";
                        btnReplaceCard.Style["border"] = "1px solid rgba(245, 158, 11, 0.2)";

                        txtOldPin.Enabled = false;
                        txtNewPin.Enabled = false;
                        txtConfirmPin.Enabled = false;
                        btnUpdatePin.Enabled = false;
                        btnUpdatePin.CssClass = "btn-auth-submit";
                        btnUpdatePin.Style["opacity"] = "0.5";
                        btnUpdatePin.Style["cursor"] = "not-allowed";
                        btnUpdatePin.Text = "PIN Update Disabled (Card Blocked)";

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
            if (phHeaderGetDebitCard != null) phHeaderGetDebitCard.Visible = (activeDebitCount < 3);

            // 2. Fetch Credit Facility info
            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            var ccAppRes = ApiClient.GetAsync<CreditCardApplicationDto>($"cards/credit-card/pending/{customerId}", token).GetAwaiter().GetResult();

            pnlCreditFacilityReview.Visible = false;
            pnlCreditFacilityActive.Visible = false;
            pnlCCRequestControls.Visible = false;
            pnlCCRequestPending.Visible = false;
            pnlCCLimitReached.Visible = false;
            if (phHeaderApplyCreditFacility != null) phHeaderApplyCreditFacility.Visible = false;

            if (facRes.Success && facRes.Data != null)
            {
                if (facRes.Data.Status == "Pending")
                {
                    pnlCreditFacilityReview.Visible = true;
                    litReviewLimit.Text = $"\u20B9{facRes.Data.TotalLimit:N2}";
                    if (phHeaderApplyCreditFacility != null) phHeaderApplyCreditFacility.Visible = false;
                }
                else if (facRes.Data.Status == "Active")
                {
                    pnlCreditFacilityActive.Visible = true;
                    litHubTotalLimit.Text = $"\u20B9{facRes.Data.TotalLimit:N2}";
                    litHubAvailableLimit.Text = $"\u20B9{facRes.Data.AvailableLimit:N2}";
                    litHubOutstanding.Text = $"\u20B9{facRes.Data.OutstandingBalance:N2}";
                    litModalOutstanding.Text = $"\u20B9{facRes.Data.OutstandingBalance:N2}";
                    hdnModalOutstanding.Value = facRes.Data.OutstandingBalance.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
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

                    if (phHeaderApplyCreditFacility != null) phHeaderApplyCreditFacility.Visible = false;
                    BindPayBillSourceDropdown();
                }
                else // Rejected or others
                {
                    if (phHeaderApplyCreditFacility != null) phHeaderApplyCreditFacility.Visible = true;
                }
            }
            else
            {
                if (phHeaderApplyCreditFacility != null) phHeaderApplyCreditFacility.Visible = true;
            }
        }

        private void BindPayBillSourceDropdown()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlPayBillSource.Items.Clear();
            var balancesDict = new Dictionary<string, decimal>();

            if (accountsRes.Success && accountsRes.Data != null)
            {
                foreach (var acc in accountsRes.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "FD")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Bal: \u20B9{acc.Balance:N2}";
                        ddlPayBillSource.Items.Add(new ListItem(text, acc.AccountId.ToString()));
                        balancesDict[acc.AccountId.ToString()] = acc.Balance;
                    }
                }
            }

            hdnAccountBalancesJson.Value = Newtonsoft.Json.JsonConvert.SerializeObject(balancesDict);
        }

        protected void rptCards_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectCard")
            {
                Session["SelectedCardId"] = e.CommandArgument.ToString();
                if (pnlPinSuccess != null) pnlPinSuccess.Visible = false;
                if (lblOldPinError != null) { lblOldPinError.Visible = false; lblOldPinError.Text = ""; }
                txtOldPin.Text = "";
                txtNewPin.Text = "";
                txtConfirmPin.Text = "";
                txtOldPin.Attributes.Remove("value");
                txtNewPin.Attributes.Remove("value");
                txtConfirmPin.Attributes.Remove("value");
                LoadCardsList();
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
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
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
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
                LoadCardsList();
                ShowSuccessMessage("Card replace request registered! A physical replacement card is being dispatched.");
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to initiate replacement.");
            }
            if (updCardsWorkspace != null) updCardsWorkspace.Update();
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
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
                return;
            }

            string selectedCardIdStr = Session["SelectedCardId"]?.ToString();
            if (string.IsNullOrEmpty(selectedCardIdStr))
            {
                if (lblOldPinError != null) { lblOldPinError.Text = "Please select a card from your card list first."; lblOldPinError.Visible = true; }
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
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
                    if (updCardsWorkspace != null) updCardsWorkspace.Update();
                    return;
                }
                if (detailsRes.Data.IsReplacementPending)
                {
                    if (lblOldPinError != null) { lblOldPinError.Text = "Cannot update PIN while card replacement is pending."; lblOldPinError.Visible = true; }
                    if (updCardsWorkspace != null) updCardsWorkspace.Update();
                    return;
                }
            }

            if (string.IsNullOrEmpty(oldPin) || string.IsNullOrEmpty(newPin) || string.IsNullOrEmpty(confirmPin))
            {
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
                return;
            }

            if (newPin != confirmPin)
            {
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
                return;
            }

            if (oldPin.Length != 4 || !oldPin.All(char.IsDigit) || newPin.Length != 4 || !newPin.All(char.IsDigit))
            {
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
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
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
            }
            else
            {
                if (pnlPinSuccess != null) pnlPinSuccess.Visible = false;
                if (lblOldPinError != null)
                {
                    lblOldPinError.Text = HttpUtility.HtmlEncode(response.Message ?? "Invalid current PIN.");
                    lblOldPinError.Visible = true;
                }
                if (updCardsWorkspace != null) updCardsWorkspace.Update();
            }
        }

        protected void btnPayBill_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string sourceAccIdStr = ddlPayBillSource.SelectedValue;
            string amountStr = txtPayBillAmount.Text.Trim();

            if (string.IsNullOrEmpty(sourceAccIdStr) || sourceAccIdStr == "0")
            {
                ShowErrorMessage("Please select a source deposit account to pay the bill.");
                return;
            }

            if (string.IsNullOrEmpty(amountStr) || !decimal.TryParse(amountStr, out decimal amount) || amount <= 0)
            {
                ShowErrorMessage("Please enter a valid positive payment amount greater than \u20B90.00.");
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
                ShowErrorMessage("Selected source deposit account could not be found.");
                return;
            }

            if (sourceAcc.Status != "Active")
            {
                ShowErrorMessage($"Source deposit account is not active (Status: {sourceAcc.Status}). Payment blocked.");
                return;
            }

            if (sourceAcc.Balance < amount)
            {
                ShowErrorMessage($"Insufficient funds in selected source account. Available Balance: \u20B9{sourceAcc.Balance:N2}.");
                return;
            }

            // 2. Verify outstanding balance debt ceiling
            int? facilityId = Session["ActiveFacilityId"] != null ? (int?)Convert.ToInt32(Session["ActiveFacilityId"]) : null;
            var facRes = ApiClient.GetAsync<CreditFacilityDto>($"cards/facility/active/{customerId}", token).GetAwaiter().GetResult();
            decimal outstanding = (facRes.Success && facRes.Data != null) ? facRes.Data.OutstandingBalance : 0m;

            if (outstanding <= 0)
            {
                ShowErrorMessage("You currently have no outstanding credit balance to pay.");
                return;
            }

            if (amount > outstanding)
            {
                ShowErrorMessage($"Payment amount exceeds current outstanding balance of \u20B9{outstanding:N2}.");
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
                    ShowErrorMessage("No active credit facility or selected credit card found to pay bill.");
                    return;
                }
                int cardId = Convert.ToInt32(selectedCardIdStr);
                response = ApiClient.PostAsync<object, object>($"cards/{cardId}/pay-bill", payload, token).GetAwaiter().GetResult();
            }

            if (response.Success)
            {
                ShowSuccessMessage($"Credit bill payment of \u20B9{amount:N2} was successful! Outstanding balance and available limit updated.");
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
            if (!Page.IsValid)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string holderName = txtDebitHolderName.Text.Trim();
            string pin = txtDebitPin.Text.Trim();
            string confirmPin = txtConfirmDebitPin.Text.Trim();

            if (string.IsNullOrEmpty(holderName))
            {
                ShowErrorMessage("Cardholder name is required.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (string.IsNullOrEmpty(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
            {
                ShowErrorMessage("PIN must be exactly 4 digits.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (string.IsNullOrEmpty(confirmPin) || confirmPin.Length != 4 || !confirmPin.All(char.IsDigit))
            {
                ShowErrorMessage("Confirm PIN must be exactly 4 digits.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (pin != confirmPin)
            {
                ShowErrorMessage("PIN and Confirm PIN do not match.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            string activeIdStr = Session["ActiveAccountId"]?.ToString();
            if (string.IsNullOrEmpty(activeIdStr))
            {
                ShowErrorMessage("Please select an active account first.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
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
                txtConfirmDebitPin.Text = "";
                ScriptManager.RegisterStartupScript(this, GetType(), "CloseDebitModalScript", "if (typeof closeDebitCardModal === 'function') { closeDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'none'; }", true);
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to issue virtual debit card.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenDebitModalScript", "if (typeof openDebitCardModal === 'function') { openDebitCardModal(); } else { var m = document.getElementById('pnlDebitCardModal'); if (m) m.style.display = 'flex'; }", true);
                LoadCardsList();
            }
        }

        protected void btnSubmitFacility_Click(object sender, EventArgs e)
        {
            Page.Validate("FacilityGroup");
            if (!Page.IsValid)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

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
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (limit < 100m || limit > 500000m)
            {
                ShowErrorMessage("Requested credit facility limit must be between \u20B9100.00 and \u20B9500,000.00.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (string.IsNullOrEmpty(incomeStr) || !decimal.TryParse(incomeStr, out decimal income) || income <= 0)
            {
                ShowErrorMessage("Please enter a valid positive monthly income.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (string.IsNullOrEmpty(source))
            {
                ShowErrorMessage("Income source is required.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                return;
            }

            if (string.IsNullOrEmpty(purpose))
            {
                ShowErrorMessage("Borrowing purpose is required.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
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

                // Clear fields
                txtFacilityLimit.Text = "";
                txtFacilityIncome.Text = "";
                txtFacilitySource.Text = "";
                txtFacilityPurpose.Text = "";

                ScriptManager.RegisterStartupScript(this, GetType(), "CloseFacilityModalScript", "if (typeof closeCreditFacilityModal === 'function') { closeCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'none'; }", true);
                LoadCardsList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to submit credit facility application.");
                ScriptManager.RegisterStartupScript(this, GetType(), "ReopenFacilityModalScript", "if (typeof openCreditFacilityModal === 'function') { openCreditFacilityModal(); } else { var m = document.getElementById('pnlCreditFacilityModal'); if (m) m.style.display = 'flex'; }", true);
                LoadCardsList();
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