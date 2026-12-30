using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class FixedDeposits : System.Web.UI.Page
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
                InitializeFixedDepositsPage();
            }
        }

        private void InitializeFixedDepositsPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            LoadFundingAccounts();
            LoadFDTenures();
            LoadFDsList();
        }

        private void LoadFundingAccounts()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlFundingAccount.Items.Clear();
            ddlFundingAccount.Items.Add(new ListItem("-- Select Funding Account --", ""));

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

        private void LoadFDTenures()
        {
            ddlFDTenure.Items.Clear();
            ddlFDTenure.Items.Add(new ListItem("-- Select Investment Tenure --", ""));
            ddlFDTenure.Items.Add(new ListItem("12 Months @ 6.50% APY (Simple Interest)", "12"));
            ddlFDTenure.Items.Add(new ListItem("24 Months @ 7.00% APY (Simple Interest)", "24"));
            ddlFDTenure.Items.Add(new ListItem("36 Months @ 7.50% APY (Simple Interest)", "36"));
            ddlFDTenure.Items.Add(new ListItem("60 Months @ 8.00% APY (Simple Interest)", "60"));
        }

        private void LoadFDsList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();

            var response = ApiClient.GetAsync<List<FDDto>>($"fds/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<FDDisplayItem>();
            bool hasFDs = false;

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                hasFDs = true;
                foreach (var f in response.Data)
                {
                    bool isSel = (f.FDId.ToString() == selectedFDIdStr);

                    // Estimate Current Value based on elapsed time: Principal + Interest accrued today
                    // Same-day rule: If closed on the same day it was opened, value remains strictly the principal amount.
                    // Maturity interest starts accruing only from the next day (elapsedDays > 0).
                    double totalDays = (f.MaturityDate.Date - f.CreatedAt.Date).TotalDays;
                    double elapsedDays = (DateTime.UtcNow.Date - f.CreatedAt.Date).TotalDays;
                    decimal totalInterest = f.MaturityAmount - f.PrincipalAmount;
                    decimal interestAccrued = 0m;

                    if (elapsedDays <= 0)
                    {
                        interestAccrued = 0m;
                    }
                    else if (DateTime.UtcNow.Date >= f.MaturityDate.Date || elapsedDays >= totalDays)
                    {
                        interestAccrued = totalInterest;
                    }
                    else if (totalDays > 0)
                    {
                        interestAccrued = Math.Round(totalInterest * (decimal)(elapsedDays / totalDays), 2);
                    }

                    decimal currentValue = f.PrincipalAmount + interestAccrued;

                    string accNo = !string.IsNullOrEmpty(f.FundingAccountNumber) ? f.FundingAccountNumber : (!string.IsNullOrEmpty(f.AccountNumber) ? f.AccountNumber : null);
                    if (string.IsNullOrEmpty(accNo) && f.FundingAccountId > 0)
                    {
                        var accItem = ddlFundingAccount.Items.FindByValue(f.FundingAccountId.ToString());
                        if (accItem != null)
                        {
                            int openParen = accItem.Text.IndexOf('(');
                            int closeParen = accItem.Text.IndexOf(')');
                            if (openParen >= 0 && closeParen > openParen)
                            {
                                accNo = accItem.Text.Substring(openParen + 1, closeParen - openParen - 1);
                            }
                        }
                    }

                    displayList.Add(new FDDisplayItem
                    {
                        FDId = f.FDId,
                        FundingAccountId = f.FundingAccountId,
                        FundingAccountNumber = accNo ?? "N/A",
                        PrincipalAmount = f.PrincipalAmount,
                        InterestRate = f.InterestRate,
                        TenureMonths = f.TenureMonths,
                        MaturityAmount = f.MaturityAmount,
                        MaturityDate = f.MaturityDate,
                        Status = f.Status,
                        AutoRenewal = f.AutoRenewal,
                        CreatedAt = f.CreatedAt,
                        ClosedDate = f.ClosedDate,
                        CurrentValue = currentValue,
                        InterestEarned = interestAccrued,
                        IsSelected = isSel
                    });
                }

                // Fallback default selection
                if (string.IsNullOrEmpty(selectedFDIdStr) || !displayList.Any(f => f.FDId.ToString() == selectedFDIdStr))
                {
                    selectedFDIdStr = displayList[0].FDId.ToString();
                    Session["SelectedFDId"] = selectedFDIdStr;
                    displayList[0].IsSelected = true;
                }
            }

            pnlEmptyState.Visible = !hasFDs;
            pnlFDWorkspace.Visible = hasFDs;

            if (hasFDs)
            {
                rptFDs.DataSource = displayList;
                rptFDs.DataBind();

                // Bind Details & Performance analytics for selected FD
                var selected = displayList.FirstOrDefault(f => f.FDId.ToString() == selectedFDIdStr);
                if (selected != null)
                {
                    // 1. Details Workspace Binds
                    litSelFDId.Text = "FD-" + selected.FDId.ToString().PadLeft(6, '0');
                    litSelLinkedAccount.Text = !string.IsNullOrEmpty(selected.FundingAccountNumber) ? selected.FundingAccountNumber : "N/A";
                    litSelCreatedDate.Text = selected.CreatedAt.ToString("dd MMM yyyy");
                    litSelStatus.Text = selected.Status;
                    litSelPrincipal.Text = $"\u20B9{selected.PrincipalAmount:N2}";
                    litSelCurrentVal.Text = $"\u20B9{selected.CurrentValue:N2}";
                    litSelInterestEarned.Text = $"\u20B9{selected.InterestEarned:N2}";
                    litSelRate.Text = $"{selected.InterestRate:N2}% APY";
                    litSelMaturityDate.Text = selected.MaturityDate.ToString("dd MMM yyyy");
                    litSelTenure.Text = $"{selected.TenureMonths} Months";
                    litSelAutoRenewal.Text = selected.AutoRenewal ? "Enabled" : "Disabled";

                    double totalDays = (selected.MaturityDate - selected.CreatedAt).TotalDays;
                    double elapsedDays = Math.Min(totalDays, (DateTime.UtcNow - selected.CreatedAt).TotalDays);
                    if (elapsedDays < 0) elapsedDays = 0;
                    double remaining = Math.Max(0, totalDays - elapsedDays);
                    litSelRemainingDays.Text = $"{Math.Ceiling(remaining)} Days";

                    // 2. Performance Workspace Binds
                    litPerfPrincipal.Text = $"\u20B9{selected.PrincipalAmount:N2}";
                    litPerfInterestEarned.Text = $"\u20B9{selected.InterestEarned:N2}";
                    litPerfCurrentValue.Text = $"\u20B9{selected.CurrentValue:N2}";
                    litPerfMaturityValue.Text = $"\u20B9{selected.MaturityAmount:N2}";

                    int progressPercent = totalDays > 0 ? (int)Math.Round((elapsedDays / totalDays) * 100.0) : 0;
                    if (progressPercent > 100) progressPercent = 100;
                    litTimeElapsedPercent.Text = $"{progressPercent}%";
                    litTimeElapsedBar.Text = $"<div class=\"progress-bar-fill\" style=\"width: {progressPercent}%; height: 8px; background: linear-gradient(135deg, var(--accent-success), var(--accent-hover)); border-radius: 4px;\"></div>";

                    // 3. Set Timeline state styles
                    litTimelineState.Text = GetTimelineHtml(selected.Status, progressPercent);

                    // 4. Set Contextual Actions Visibility
                    phActiveActions.Visible = (selected.Status == "Active");
                    phMaturedActions.Visible = (selected.Status == "Matured");
                    phClosedActions.Visible = (selected.Status == "Closed" || selected.Status == "Settled");

                    // 5. Lifecycle History bind
                    BindFDHistory(selected);
                }
            }
        }

        private string GetTimelineHtml(string status, int progressPercent)
        {
            bool isAccruing = status == "Active" || status == "Matured";
            bool isMatured = progressPercent >= 100 || status == "Matured";
            bool isClosed = status == "Closed" || status == "Settled";

            string class1 = "timeline-dot active-success";
            string class2 = isAccruing ? "timeline-dot active-primary" : "timeline-dot";
            string class3 = isMatured ? "timeline-dot active-primary" : "timeline-dot";
            string class4 = isClosed ? "timeline-dot active-danger" : "timeline-dot";

            string step1Active = "completed";
            string step2Active = isAccruing ? "completed" : "";
            string step3Active = isMatured ? "completed" : "";
            string step4Active = isClosed ? "completed" : "";

            return $@"
                <div class='timeline-track'>
                    <div class='timeline-step {step1Active}'>
                        <div class='{class1}'></div>
                        <span class='timeline-label'>Opened</span>
                    </div>
                    <div class='timeline-step {step2Active}'>
                        <div class='{class2}'></div>
                        <span class='timeline-label'>Accruing</span>
                    </div>
                    <div class='timeline-step {step3Active}'>
                        <div class='{class3}'></div>
                        <span class='timeline-label'>Maturity Date</span>
                    </div>
                    <div class='timeline-step {step4Active}'>
                        <div class='{class4}'></div>
                        <span class='timeline-label'>Settled / Closed</span>
                    </div>
                </div>";
        }

        private void BindFDHistory(FDDisplayItem fd)
        {
            var logs = new List<FDHistoryLog>();

            // 1. Initial Deposit & Contract Opening
            logs.Add(new FDHistoryLog
            {
                Date = fd.CreatedAt.ToString("dd MMM yyyy HH:mm"),
                Event = "CREATED",
                Description = $"Fixed Deposit contract opened (Tenure: {fd.TenureMonths} Months @ {fd.InterestRate:N2}% APY Simple Interest). Expected Maturity: \u20B9{fd.MaturityAmount:N2} on {fd.MaturityDate:dd MMM yyyy}.",
                Amount = $"+\u20B9{fd.PrincipalAmount:N2}"
            });

            // 2. Linked Funding Transfer
            logs.Add(new FDHistoryLog
            {
                Date = fd.CreatedAt.ToString("dd MMM yyyy HH:mm"),
                Event = "DEBIT",
                Description = $"Principal fund transferred from linked account {fd.FundingAccountNumber}.",
                Amount = $"-\u20B9{fd.PrincipalAmount:N2}"
            });

            // 3. Auto-Renewal / Settlement Configuration
            logs.Add(new FDHistoryLog
            {
                Date = fd.CreatedAt.ToString("dd MMM yyyy"),
                Event = "CONFIG",
                Description = fd.AutoRenewal 
                    ? "Auto-Renewal enabled: Principal & yield will reinvest automatically upon maturity." 
                    : "Standard settlement configured: Funds will credit back to linked account upon maturity.",
                Amount = "Active"
            });

            // 4. Monthly Accrual Milestones over time
            DateTime now = DateTime.UtcNow;
            if (fd.PrincipalAmount > 0 && fd.TenureMonths > 0)
            {
                decimal totalExpectedInterest = fd.MaturityAmount - fd.PrincipalAmount;
                decimal monthlyInterest = Math.Round(totalExpectedInterest / fd.TenureMonths, 2);

                int monthsPassed = 0;
                DateTime milestoneDate = fd.CreatedAt.AddMonths(1);

                while (milestoneDate <= now && monthsPassed < fd.TenureMonths)
                {
                    monthsPassed++;
                    decimal cumulative = Math.Min(totalExpectedInterest, monthlyInterest * monthsPassed);
                    logs.Add(new FDHistoryLog
                    {
                        Date = milestoneDate.ToString("dd MMM yyyy"),
                        Event = "INTEREST ACCRUED",
                        Description = $"Month {monthsPassed}/{fd.TenureMonths} simple interest accrued (Cumulative Yield: \u20B9{cumulative:N2}).",
                        Amount = $"+\u20B9{monthlyInterest:N2}"
                    });
                    milestoneDate = milestoneDate.AddMonths(1);
                }
            }

            // 5. Active Current Valuation / Yield Checkpoint
            if (fd.Status == "Active")
            {
                logs.Add(new FDHistoryLog
                {
                    Date = "Today (" + DateTime.UtcNow.ToString("dd MMM yyyy") + ")",
                    Event = "INTEREST CREDITED",
                    Description = $"Accrued interest updated. Current estimated portfolio valuation: \u20B9{fd.CurrentValue:N2}.",
                    Amount = $"+\u20B9{fd.InterestEarned:N2}"
                });
            }

            // 6. Maturity Event
            if (fd.Status == "Matured" || (fd.Status == "Closed" && (fd.ClosedDate == null || fd.ClosedDate >= fd.MaturityDate)))
            {
                logs.Add(new FDHistoryLog
                {
                    Date = fd.MaturityDate.ToString("dd MMM yyyy"),
                    Event = "MATURED",
                    Description = $"Fixed Deposit reached full maturity tenure of {fd.TenureMonths} months. Total payout unlocked: \u20B9{fd.MaturityAmount:N2}.",
                    Amount = $"+\u20B9{fd.MaturityAmount - fd.PrincipalAmount:N2}"
                });
            }

            // 7. Settlement or Early Liquidation
            if (fd.Status == "Closed" || fd.Status == "Settled")
            {
                DateTime settleDate = fd.ClosedDate ?? fd.MaturityDate;
                bool isEarly = settleDate < fd.MaturityDate;
                logs.Add(new FDHistoryLog
                {
                    Date = settleDate.ToString("dd MMM yyyy HH:mm"),
                    Event = isEarly ? "LIQUIDATED" : "SETTLED",
                    Description = isEarly 
                        ? $"Fixed Deposit liquidated early before maturity. Principal refund credited to linked account {fd.FundingAccountNumber}."
                        : $"Maturity payout credited to linked account {fd.FundingAccountNumber}.",
                    Amount = $"-\u20B9{fd.MaturityAmount:N2}"
                });
            }

            gvFDHistory.DataSource = logs;
            gvFDHistory.DataBind();
        }

        protected void rptFDs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectFD")
            {
                Session["SelectedFDId"] = e.CommandArgument.ToString();
                LoadFDsList();
            }
        }

        protected void btnOpenCreateFDModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            cvFDGeneralError.IsValid = true;
            cvFDGeneralError.ErrorMessage = "";
            UpdateLiveFDCalculator();
            btnCreateFD.Enabled = chkTerms.Checked;
            pnlCreateFDModal.Visible = true;
            updCreateFDModal.Update();
        }

        protected void btnCancelCreateFDModal_Click(object sender, EventArgs e)
        {
            pnlCreateFDModal.Visible = false;
            updCreateFDModal.Update();
        }

        protected void ddlFDTenure_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateLiveFDCalculator();
            updCreateFDModal.Update();
        }

        protected void txtFDPrincipal_TextChanged(object sender, EventArgs e)
        {
            UpdateLiveFDCalculator();
            updCreateFDModal.Update();
        }

        protected void chkTerms_CheckedChanged(object sender, EventArgs e)
        {
            btnCreateFD.Enabled = chkTerms.Checked;
            updCreateFDModal.Update();
        }

        private void UpdateLiveFDCalculator()
        {
            string principalStr = txtFDPrincipal.Text.Trim();
            string tenureStr = ddlFDTenure.SelectedValue;

            int tenure = int.TryParse(tenureStr, out var t) ? t : 12;
            decimal rate = 6.50m;
            if (tenure == 24) rate = 7.00m;
            else if (tenure == 36) rate = 7.50m;
            else if (tenure == 60) rate = 8.00m;

            litLiveRate.Text = $"{rate:F2}% APY";

            if (decimal.TryParse(principalStr, out decimal principal) && principal > 0)
            {
                decimal interest = principal * rate * (tenure / 12.0m) / 100.0m;
                decimal maturityValue = principal + interest;
                litLiveMaturity.Text = $"\u20B9{maturityValue:N2}";
            }
            else
            {
                litLiveMaturity.Text = "\u20B90.00";
            }
        }

        protected void btnCreateFD_Click(object sender, EventArgs e)
        {
            // Reset all validator states
            cvFundingAccount.IsValid = true;
            cvFundingAccount.ErrorMessage = "";
            rfvFDPrincipal.IsValid = true;
            revFDPrincipal.IsValid = true;
            cvFDPrincipal.IsValid = true;
            cvFDPrincipal.ErrorMessage = "";
            cvFDTenure.IsValid = true;
            cvFDTenure.ErrorMessage = "";
            cvTerms.IsValid = true;
            cvTerms.ErrorMessage = "";
            cvFDGeneralError.IsValid = true;
            cvFDGeneralError.ErrorMessage = "";

            Page.Validate("CreateFDGroup");

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 1. Terms & Conditions Agreement Validation (Rule 4)
            if (!chkTerms.Checked)
            {
                cvTerms.ErrorMessage = "You must accept the early liquidation penalty rules & conditions before proceeding.";
                cvTerms.IsValid = false;
            }

            // 2. Customer Profile & KYC Status Validations (Rule 5)
            var custResp = ApiClient.GetAsync<CustomerProfileDto>($"customers/{customerId}", token).GetAwaiter().GetResult();
            if (!custResp.Success || custResp.Data == null)
            {
                cvFDGeneralError.ErrorMessage = "Unable to verify customer profile status. Please try again.";
                cvFDGeneralError.IsValid = false;
            }
            else
            {
                var customer = custResp.Data;
                if (!customer.IsActive)
                {
                    cvFDGeneralError.ErrorMessage = "Your customer profile is currently inactive or suspended. Fixed Deposit creation is prohibited.";
                    cvFDGeneralError.IsValid = false;
                }
                if (customer.KYCStatus != "Verified")
                {
                    cvFDGeneralError.ErrorMessage = $"KYC Verification required: Your KYC status is '{customer.KYCStatus ?? "Pending"}'. Only KYC-verified customers can open Fixed Deposits.";
                    cvFDGeneralError.IsValid = false;
                }
            }

            // 3. Funding Account Validations (Rule 1)
            string fundingIdStr = ddlFundingAccount.SelectedValue;
            AccountDto selectedAccount = null;

            if (string.IsNullOrEmpty(fundingIdStr) || fundingIdStr == "0")
            {
                cvFundingAccount.ErrorMessage = "A valid funding account must be selected from the dropdown.";
                cvFundingAccount.IsValid = false;
            }
            else if (int.TryParse(fundingIdStr, out int accId))
            {
                var accListResp = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                if (!accListResp.Success || accListResp.Data == null)
                {
                    cvFundingAccount.ErrorMessage = "Unable to retrieve account details for verification.";
                    cvFundingAccount.IsValid = false;
                }
                else
                {
                    selectedAccount = accListResp.Data.FirstOrDefault(a => a.AccountId == accId);
                    if (selectedAccount == null)
                    {
                        cvFundingAccount.ErrorMessage = "The selected funding account does not belong to your authenticated customer profile.";
                        cvFundingAccount.IsValid = false;
                    }
                    else
                    {
                        // Account Type Restriction: Must be Savings or Checking
                        if (selectedAccount.AccountType == "Fixed Deposit")
                        {
                            cvFundingAccount.ErrorMessage = "Fixed Deposit accounts cannot be used as funding sources. Please select a Savings or Checking account.";
                            cvFundingAccount.IsValid = false;
                        }
                        // Account Status Check: Must be Active
                        else if (selectedAccount.Status != "Active")
                        {
                            cvFundingAccount.ErrorMessage = $"The selected funding account is {selectedAccount.Status}. Fixed Deposit creation is strictly prohibited.";
                            cvFundingAccount.IsValid = false;
                        }
                    }
                }
            }

            // 4. Investment Principal Amount Validations (Rule 2)
            string principalStr = txtFDPrincipal.Text.Trim();
            decimal principal = 0;

            if (string.IsNullOrEmpty(principalStr))
            {
                rfvFDPrincipal.IsValid = false;
            }
            else if (!decimal.TryParse(principalStr, out principal) || principal <= 0)
            {
                cvFDPrincipal.ErrorMessage = "Please enter a valid positive numerical amount greater than zero.";
                cvFDPrincipal.IsValid = false;
            }
            else if (principal < 1000m)
            {
                cvFDPrincipal.ErrorMessage = "Minimum principal investment is \u20B91,000.00.";
                cvFDPrincipal.IsValid = false;
            }
            else if (principal > 10000000m)
            {
                cvFDPrincipal.ErrorMessage = "Maximum principal investment cap is \u20B910,000,000.00 (\u20B91 Crore).";
                cvFDPrincipal.IsValid = false;
            }
            else if (selectedAccount != null && cvFundingAccount.IsValid)
            {
                // Available Balance Sufficiency Check
                if (selectedAccount.Balance < principal)
                {
                    cvFDPrincipal.ErrorMessage = $"Insufficient available balance in selected account (\u20B9{selectedAccount.Balance:N2}). Required: \u20B9{principal:N2}.";
                    cvFDPrincipal.IsValid = false;
                }
                // Minimum Balance Limit Enforcer
                else if (selectedAccount.Balance - principal < selectedAccount.MinimumBalance)
                {
                    decimal maxInvestable = Math.Max(0, selectedAccount.Balance - selectedAccount.MinimumBalance);
                    cvFDPrincipal.ErrorMessage = $"Investment would drop funding account balance below the mandatory minimum of \u20B9{selectedAccount.MinimumBalance:N2}. Max investable: \u20B9{maxInvestable:N2}.";
                    cvFDPrincipal.IsValid = false;
                }
            }

            // 5. Tenure & Rate Validations (Rule 3)
            string tenureStr = ddlFDTenure.SelectedValue;
            int tenure = 0;

            if (string.IsNullOrEmpty(tenureStr) || !int.TryParse(tenureStr, out tenure) || (tenure != 12 && tenure != 24 && tenure != 36 && tenure != 60))
            {
                cvFDTenure.ErrorMessage = "A valid tenure duration must be selected from the permitted regulatory options (12, 24, 36, or 60 Months).";
                cvFDTenure.IsValid = false;
            }

            // Check combined validation validity
            if (!Page.IsValid || !cvFundingAccount.IsValid || !rfvFDPrincipal.IsValid || !revFDPrincipal.IsValid || !cvFDPrincipal.IsValid || !cvFDTenure.IsValid || !cvTerms.IsValid || !cvFDGeneralError.IsValid)
            {
                updCreateFDModal.Update();
                return;
            }

            // Determine regulatory rate
            decimal interestRate = 6.50m;
            if (tenure == 24) interestRate = 7.00m;
            else if (tenure == 36) interestRate = 7.50m;
            else if (tenure == 60) interestRate = 8.00m;

            int fundingAccountId = Convert.ToInt32(fundingIdStr);
            bool autoRenewal = chkAutoRenewal.Checked;

            var payload = new
            {
                CustomerId = customerId,
                FundingAccountId = fundingAccountId,
                BranchId = 1,
                PrincipalAmount = principal,
                InterestRate = interestRate,
                TenureMonths = tenure,
                AutoRenewal = autoRenewal
            };

            var response = ApiClient.PostAsync<object, FDResultResponse>("fds/create", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage($"Fixed Deposit investment contract of \u20B9{principal:N2} ({tenure} Months @ {interestRate:N2}% APY) successfully provisioned!");
                txtFDPrincipal.Text = "";
                chkAutoRenewal.Checked = false;
                chkTerms.Checked = false;
                if (ddlFundingAccount.Items.Count > 0) ddlFundingAccount.SelectedIndex = 0;
                if (ddlFDTenure.Items.Count > 0) ddlFDTenure.SelectedIndex = 0;

                // Close modal via C# Visible property
                pnlCreateFDModal.Visible = false;

                LoadFundingAccounts();
                LoadFDsList();
                updFDWorkspace.Update();
                updCreateFDModal.Update();
            }
            else
            {
                cvFDGeneralError.ErrorMessage = response.Message ?? "Failed to provision Fixed Deposit.";
                cvFDGeneralError.IsValid = false;
                updCreateFDModal.Update();
            }
        }

        protected void btnLiquidateFD_Click(object sender, EventArgs e)
        {
            OpenCloseFDModal(isSettlement: false);
        }

        protected void btnRenewMatured_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"fds/{fdId}/renew", null, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Fixed Deposit matured principal and interest successfully reinvested!");
                LoadFundingAccounts();
                LoadFDsList();
                updFDWorkspace.Update();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to reinvest matured Fixed Deposit.");
                updFDWorkspace.Update();
            }
        }

        protected void btnSettleMatured_Click(object sender, EventArgs e)
        {
            OpenCloseFDModal(isSettlement: true);
        }

        private void OpenCloseFDModal(bool isSettlement)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            cvCloseDestinationAccount.IsValid = true;
            cvCloseDestinationAccount.ErrorMessage = "";
            cvCloseFDGeneralError.IsValid = true;
            cvCloseFDGeneralError.ErrorMessage = "";

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var fdResp = ApiClient.GetAsync<FDDto>($"fds/{fdId}", token).GetAwaiter().GetResult();
            if (!fdResp.Success || fdResp.Data == null)
            {
                ShowErrorMessage("Unable to fetch fixed deposit details for closure.");
                updFDWorkspace.Update();
                return;
            }

            var fd = fdResp.Data;

            // Calculate current maturity payout value based on same-day rule
            double totalDays = (fd.MaturityDate.Date - fd.CreatedAt.Date).TotalDays;
            double elapsedDays = (DateTime.UtcNow.Date - fd.CreatedAt.Date).TotalDays;
            decimal totalInterest = fd.MaturityAmount - fd.PrincipalAmount;
            decimal payoutAmount = fd.PrincipalAmount;

            if (elapsedDays <= 0)
            {
                // Same day rule: stays strictly principal
                payoutAmount = fd.PrincipalAmount;
            }
            else if (DateTime.UtcNow.Date >= fd.MaturityDate.Date || elapsedDays >= totalDays)
            {
                payoutAmount = fd.MaturityAmount;
            }
            else if (totalDays > 0)
            {
                decimal accrued = Math.Round(totalInterest * (decimal)(elapsedDays / totalDays), 2);
                payoutAmount = fd.PrincipalAmount + accrued;
            }

            litCloseModalHeading.Text = (isSettlement || fd.Status == "Matured") ? "Settle Fixed Deposit Payout" : "Liquidate Fixed Deposit";
            litCloseModalFDId.Text = $"FD-{fd.FDId:D6}";
            litCloseModalPrincipal.Text = $"\u20B9{fd.PrincipalAmount:N2}";
            litCloseModalPayout.Text = $"\u20B9{payoutAmount:N2}";

            // Populate destination accounts dropdown
            ddlCloseDestinationAccount.Items.Clear();
            ddlCloseDestinationAccount.Items.Add(new ListItem("-- Select Destination Credit Account --", ""));

            var accResp = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accResp.Success && accResp.Data != null)
            {
                foreach (var acc in accResp.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "Fixed Deposit")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Balance: \u20B9{acc.Balance:N2}";
                        var item = new ListItem(text, acc.AccountId.ToString());
                        if (acc.AccountId == fd.FundingAccountId)
                        {
                            item.Selected = true;
                        }
                        ddlCloseDestinationAccount.Items.Add(item);
                    }
                }
            }

            pnlCloseFDModal.Visible = true;
            updCloseFDModal.Update();
        }

        protected void btnCancelCloseFDModal_Click(object sender, EventArgs e)
        {
            pnlCloseFDModal.Visible = false;
            updCloseFDModal.Update();
        }

        protected void btnConfirmCloseFD_Click(object sender, EventArgs e)
        {
            cvCloseDestinationAccount.IsValid = true;
            cvCloseDestinationAccount.ErrorMessage = "";
            cvCloseFDGeneralError.IsValid = true;
            cvCloseFDGeneralError.ErrorMessage = "";

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            string token = Session["Token"].ToString();

            string destVal = ddlCloseDestinationAccount.SelectedValue;
            if (string.IsNullOrEmpty(destVal) || !int.TryParse(destVal, out int destinationAccountId) || destinationAccountId <= 0)
            {
                cvCloseDestinationAccount.ErrorMessage = "Please select a valid destination account to receive the payout.";
                cvCloseDestinationAccount.IsValid = false;
                updCloseFDModal.Update();
                return;
            }

            var payload = new
            {
                destinationAccountId = destinationAccountId
            };

            var response = ApiClient.PostAsync<object, object>($"fds/{fdId}/close", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Fixed Deposit closed and current maturity value successfully credited to your selected account.");
                pnlCloseFDModal.Visible = false;
                LoadFundingAccounts();
                LoadFDsList();
                updFDWorkspace.Update();
                updCloseFDModal.Update();
            }
            else
            {
                cvCloseFDGeneralError.ErrorMessage = response.Message ?? "Failed to close Fixed Deposit.";
                cvCloseFDGeneralError.IsValid = false;
                updCloseFDModal.Update();
            }
        }

        protected void btnToggleAutoRenewal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedFDIdStr = Session["SelectedFDId"]?.ToString();
            if (string.IsNullOrEmpty(selectedFDIdStr)) return;

            int fdId = Convert.ToInt32(selectedFDIdStr);
            string token = Session["Token"].ToString();

            var response = ApiClient.PutAsync<object, object>($"fds/{fdId}/toggle-renewal", null, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage(response.Message ?? "Fixed Deposit Auto-Renewal settings successfully toggled!");
                LoadFundingAccounts();
                LoadFDsList();
                updFDWorkspace.Update();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to toggle Auto-Renewal settings.");
                updFDWorkspace.Update();
            }
        }

        protected string GetEventBadgeClass(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return "account-type-badge badge-savings";

            string ev = eventName.ToUpper();
            if (ev.Contains("CREATED") || ev.Contains("OPENED") || ev.Contains("DEPOSIT"))
                return "account-type-badge badge-fd";

            if (ev.Contains("INTEREST") || ev.Contains("ACCRUED") || ev.Contains("CREDITED") || ev.Contains("REINVEST"))
                return "account-type-badge badge-savings";

            if (ev.Contains("VALUATION") || ev.Contains("CONFIG") || ev.Contains("RENEWAL") || ev.Contains("ACTIVE"))
                return "account-type-badge badge-current";

            if (ev.Contains("WITHDRAW") || ev.Contains("CLOSE") || ev.Contains("LIQUIDATE") || ev.Contains("SETTLE") || ev.Contains("PENALTY") || ev.Contains("DEBIT") || ev.Contains("MATURED"))
                return "account-type-badge badge-danger";

            return "account-type-badge badge-current";
        }

        protected string GetDeltaStyle(string amount)
        {
            if (string.IsNullOrEmpty(amount)) return "";
            if (amount.Contains("+")) return "color: var(--accent-success); font-weight: 700;";
            if (amount.Contains("-")) return "color: var(--accent-danger); font-weight: 700;";
            return "color: var(--text-primary); font-weight: 600;";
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

    public class FDDisplayItem
    {
        public int FDId { get; set; }
        public int FundingAccountId { get; set; }
        public string FundingAccountNumber { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MaturityAmount { get; set; }
        public DateTime MaturityDate { get; set; }
        public string Status { get; set; }
        public bool AutoRenewal { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedDate { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal InterestEarned { get; set; }
        public bool IsSelected { get; set; }
    }

    public class FDHistoryLog
    {
        public string Date { get; set; }
        public string Event { get; set; }
        public string Description { get; set; }
        public string Amount { get; set; }
    }
}