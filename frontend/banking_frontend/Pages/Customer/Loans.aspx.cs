using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class Loans : System.Web.UI.Page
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
                InitializeLoansPage();
            }
        }

        private void InitializeLoansPage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            LoadFundingAccounts();
            LoadApplyTypeOptions();
            LoadApplyTenureOptions();
            LoadApplyDisbursementAccounts();
            LoadLoansList();
        }

        private void LoadApplyTypeOptions()
        {
            ddlApplyType.Items.Clear();
            ddlApplyType.Items.Add(new ListItem("-- Select Loan Classification --", ""));
            ddlApplyType.Items.Add(new ListItem("Personal Loan (10.50% Interest)", "Personal"));
            ddlApplyType.Items.Add(new ListItem("Vehicle Loan (8.50% Interest)", "Vehicle"));
            ddlApplyType.Items.Add(new ListItem("Education Loan (6.00% Interest)", "Education"));
        }

        private void LoadApplyTenureOptions()
        {
            ddlApplyTenure.Items.Clear();
            ddlApplyTenure.Items.Add(new ListItem("-- Select Repayment Tenure --", ""));
            ddlApplyTenure.Items.Add(new ListItem("12 Months", "12"));
            ddlApplyTenure.Items.Add(new ListItem("24 Months", "24"));
            ddlApplyTenure.Items.Add(new ListItem("36 Months", "36"));
            ddlApplyTenure.Items.Add(new ListItem("60 Months", "60"));
        }

        private void LoadApplyDisbursementAccounts()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();

            ddlApplyDisbursementAccount.Items.Clear();
            ddlApplyDisbursementAccount.Items.Add(new ListItem("-- Select Destination Account --", ""));

            if (response.Success && response.Data != null)
            {
                foreach (var acc in response.Data)
                {
                    if (acc.Status == "Active" && acc.AccountType != "Fixed Deposit")
                    {
                        string text = $"{acc.AccountType} Account ({acc.AccountNumber}) - Balance: \u20B9{acc.Balance:N2}";
                        ddlApplyDisbursementAccount.Items.Add(new ListItem(text, acc.AccountId.ToString()));
                    }
                }
            }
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

        private void LoadLoansList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedLoanIdStr = Session["SelectedLoanId"]?.ToString();

            var response = ApiClient.GetAsync<List<LoanDto>>($"loans/history/customer/{customerId}", token).GetAwaiter().GetResult();

            var displayList = new List<LoanDisplayItem>();
            bool hasLoans = false;

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                hasLoans = true;
                foreach (var l in response.Data)
                {
                    bool isSel = (l.LoanId.ToString() == selectedLoanIdStr);

                    // Calculate Monthly EMI: (Principal + Total Interest) / Tenure
                    decimal totalInterest = l.LoanAmount * l.InterestRate * (l.TenureMonths / 12.0m) / 100.0m;
                    decimal totalDebt = l.LoanAmount + totalInterest;
                    decimal emiAmount = l.TenureMonths > 0 ? Math.Round(totalDebt / l.TenureMonths, 2) : 0m;

                    string typeStr = "Personal Loan";
                    if (l.InterestRate == 8.5m || l.InterestRate == 8.50m) typeStr = "Vehicle Loan";
                    else if (l.InterestRate == 6.0m || l.InterestRate == 6.00m) typeStr = "Education Loan";

                    displayList.Add(new LoanDisplayItem
                    {
                        LoanId = l.LoanId,
                        LoanType = typeStr,
                        OriginalAmount = l.LoanAmount,
                        RemainingBalance = l.RemainingBalance,
                        InterestRate = l.InterestRate,
                        TenureMonths = l.TenureMonths,
                        MonthlyEMI = emiAmount,
                        Status = l.Status == "Closed" ? "Paid" : (l.Status == "Active" ? "Approved" : l.Status),
                        IsSelected = isSel,
                        AppliedDate = l.AppliedDate,
                        ApprovedDate = l.ApprovedDate
                    });
                }

                // Fallback default selection
                if (string.IsNullOrEmpty(selectedLoanIdStr) || !displayList.Any(l => l.LoanId.ToString() == selectedLoanIdStr))
                {
                    selectedLoanIdStr = displayList[0].LoanId.ToString();
                    Session["SelectedLoanId"] = selectedLoanIdStr;
                    displayList[0].IsSelected = true;
                }
            }

            pnlEmptyState.Visible = !hasLoans;
            pnlLoansWorkspace.Visible = hasLoans;

            bool hasPendingLoan = false;
            int activeLoansCount = 0;
            int pendingLoansCount = 0;
            if (response.Success && response.Data != null)
            {
                hasPendingLoan = response.Data.Any(l => l.Status == "Applied" || l.Status == "Pending");
                activeLoansCount = response.Data.Count(l => l.Status == "Active" || l.Status == "Approved");
                pendingLoansCount = response.Data.Count(l => l.Status == "Applied" || l.Status == "Pending");
            }
            int totalLoansCount = activeLoansCount + pendingLoansCount;

            if (totalLoansCount >= 5)
            {
                btnOpenApplyModal.Visible = false;
                btnOpenApplyModalEmpty.Visible = false;
            }
            else
            {
                btnOpenApplyModal.Visible = true;
                btnOpenApplyModalEmpty.Visible = true;

                btnOpenApplyModal.Enabled = !hasPendingLoan;
                btnOpenApplyModalEmpty.Enabled = !hasPendingLoan;

                if (hasPendingLoan)
                {
                    btnOpenApplyModal.Text = "Pending Approval";
                    btnOpenApplyModal.ToolTip = "You currently have a loan application pending review.";
                    btnOpenApplyModalEmpty.Text = "Pending Approval";
                    btnOpenApplyModalEmpty.ToolTip = "You currently have a loan application pending review.";
                }
                else
                {
                    btnOpenApplyModal.Text = "+ Apply for Loan";
                    btnOpenApplyModal.ToolTip = "";
                    btnOpenApplyModalEmpty.Text = "Apply for New Loan";
                    btnOpenApplyModalEmpty.ToolTip = "";
                }
            }

            if (hasLoans)
            {
                rptLoans.DataSource = displayList;
                rptLoans.DataBind();

                // Bind Details, EMI Schedules and Pay EMI form for selected loan
                var selected = displayList.FirstOrDefault(l => l.LoanId.ToString() == selectedLoanIdStr);
                if (selected != null)
                {
                    if (selected.Status == "Applied" || selected.Status == "Pending")
                    {
                        pnlActiveLoanView.Visible = false;
                        pnlPendingLoanView.Visible = true;
                        pnlRejectedLoanView.Visible = false;

                        litPendingMsg.Text = $"Your loan application for LN-{selected.LoanId.ToString().PadLeft(6, '0')} (Original Principal: \u20B9{selected.OriginalAmount:N2}) was submitted successfully on {selected.AppliedDate:dd MMM yyyy} and is currently under review by the administrator. Once approved, the details and EMI schedules will be shown here.";
                    }
                    else if (selected.Status == "Rejected")
                    {
                        pnlActiveLoanView.Visible = false;
                        pnlPendingLoanView.Visible = false;
                        pnlRejectedLoanView.Visible = true;

                        // Fetch detailed loan to get RejectionReason if available
                        string rejectionReason = "No reason provided by the administrator.";
                        try
                        {
                            var detailsRes = ApiClient.GetAsync<LoanDto>($"loans/{selected.LoanId}", token).GetAwaiter().GetResult();
                            if (detailsRes.Success && detailsRes.Data != null && !string.IsNullOrEmpty(detailsRes.Data.RejectionReason))
                            {
                                rejectionReason = detailsRes.Data.RejectionReason;
                            }
                        }
                        catch { }

                        litRejectedMsg.Text = $"This loan request (LN-{selected.LoanId.ToString().PadLeft(6, '0')}) has been rejected by the administrator.<br/><br/><strong style='color: var(--text-primary);'>Reason for Rejection:</strong> {rejectionReason}";
                    }
                    else
                    {
                        pnlActiveLoanView.Visible = true;
                        pnlPendingLoanView.Visible = false;
                        pnlRejectedLoanView.Visible = false;

                        // 1. Details Bind
                        litSelLoanId.Text = "LN-" + selected.LoanId.ToString().PadLeft(6, '0');
                        litSelLoanType.Text = selected.LoanType;
                        litSelStatus.Text = selected.Status;
                        litSelOriginal.Text = $"\u20B9{selected.OriginalAmount:N2}";
                        litSelRemaining.Text = $"\u20B9{selected.RemainingBalance:N2}";
                        litSelRate.Text = $"{selected.InterestRate:N2}%";
                        litSelEMI.Text = $"\u20B9{selected.MonthlyEMI:N2}";
                        litSelStart.Text = selected.AppliedDate.ToString("dd MMM yyyy");
                        litSelEnd.Text = selected.ApprovedDate.HasValue 
                            ? selected.ApprovedDate.Value.AddMonths(selected.TenureMonths).ToString("dd MMM yyyy")
                            : "N/A";
                        
                        // Progress Calculation
                        decimal totalDebt = selected.OriginalAmount + (selected.OriginalAmount * selected.InterestRate * (selected.TenureMonths / 12.0m) / 100.0m);
                        decimal paidAmount = Math.Max(0m, totalDebt - selected.RemainingBalance);
                        decimal progressPercent = totalDebt > 0 ? (paidAmount / totalDebt) * 100.0m : 0m;
                        
                        if (selected.RemainingBalance == 0 || selected.Status == "Closed" || selected.Status == "Paid")
                        {
                            progressPercent = 100.00m;
                        }
                        else
                        {
                            if (progressPercent >= 100.00m)
                            {
                                progressPercent = 99.99m;
                            }
                            else if (progressPercent < 0m)
                            {
                                progressPercent = 0m;
                            }
                        }
                        
                        string progressStr = progressPercent.ToString("F2");
                        string remainingStr = (100.00m - progressPercent).ToString("F2");
                        
                        litProgressPercent.Text = $"{progressStr}%";
                        litProgressRemaining.Text = $"{remainingStr}%";
                        litProgressBarFill.Text = $"<div class=\"progress-bar-fill\" style=\"width: {progressStr}%; height: 8px; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); border-radius: 4px;\"></div>";

                        // Hide Pay EMI button if loan is fully paid / closed
                        btnOpenPayEmiModal.Visible = selected.Status != "Closed" && selected.Status != "Paid" && selected.RemainingBalance > 0;

                        // 2. Schedule & Next Due Bind
                        var schedRes = ApiClient.GetAsync<List<EmiScheduleItem>>($"loans/{selected.LoanId}/schedule", token).GetAwaiter().GetResult();
                        if (schedRes.Success && schedRes.Data != null && schedRes.Data.Count > 0)
                        {
                            var nextPending = schedRes.Data.FirstOrDefault(s => s.Status == "Pending");
                            var paidList = schedRes.Data.Where(s => s.Status == "Paid").ToList();

                            litNextEMIAmount.Text = nextPending != null ? $"\u20B9{nextPending.EMIAmount:N2}" : "\u20B90.00";
                            litNextDueDate.Text = nextPending != null ? nextPending.DueDate.ToString("dd MMM yyyy") : "N/A";
                            litRemainingInstallments.Text = schedRes.Data.Count(s => s.Status == "Pending").ToString();
                            
                            litLastEMIPaid.Text = paidList.Count > 0 
                                ? paidList.OrderByDescending(p => p.DueDate).First().DueDate.ToString("dd MMM yyyy")
                                : "None";

                            // Pre-fill Pay EMI input textbox
                            if (nextPending != null)
                            {
                                txtPayEMIAmount.Text = nextPending.EMIAmount.ToString("F2");
                            }
                            else
                            {
                                txtPayEMIAmount.Text = "0.00";
                            }
                        }
                        else
                        {
                            litNextEMIAmount.Text = $"\u20B9{selected.MonthlyEMI:N2}";
                            litNextDueDate.Text = "15th Next Month";
                            litRemainingInstallments.Text = selected.TenureMonths.ToString();
                            litLastEMIPaid.Text = "None";
                            txtPayEMIAmount.Text = selected.MonthlyEMI.ToString("F2");
                        }
                    }
                }
            }
        }

        protected void rptLoans_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectLoan")
            {
                Session["SelectedLoanId"] = e.CommandArgument.ToString();
                LoadLoansList();
                updLoansWorkspace.Update();
            }
        }

        protected void btnOpenApplyModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            cvApplyGeneralError.IsValid = true;
            cvApplyGeneralError.ErrorMessage = "";
            UpdateLiveLoanCalculator();
            pnlApplyLoanModal.Visible = true;
            updApplyLoanModal.Update();
        }

        protected void btnCancelApplyLoanModal_Click(object sender, EventArgs e)
        {
            pnlApplyLoanModal.Visible = false;
            updApplyLoanModal.Update();
        }

        protected void ddlApplyType_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateLiveLoanCalculator();
            updApplyLoanModal.Update();
        }

        protected void ddlApplyTenure_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateLiveLoanCalculator();
            updApplyLoanModal.Update();
        }

        protected void txtApplyAmount_TextChanged(object sender, EventArgs e)
        {
            UpdateLiveLoanCalculator();
            updApplyLoanModal.Update();
        }

        private void UpdateLiveLoanCalculator()
        {
            string amountStr = txtApplyAmount.Text.Trim();
            string type = ddlApplyType.SelectedValue;
            string tenureStr = ddlApplyTenure.SelectedValue;

            decimal rate = 10.50m;
            if (type == "Vehicle") rate = 8.50m;
            else if (type == "Education") rate = 6.00m;

            litLiveLoanRate.Text = $"{rate:F2}% p.a.";

            if (decimal.TryParse(amountStr, out decimal amount) && amount > 0 && int.TryParse(tenureStr, out int tenure) && tenure > 0)
            {
                decimal totalInterest = amount * rate * (tenure / 12.0m) / 100.0m;
                decimal totalDebt = amount + totalInterest;
                decimal emi = totalDebt / tenure;
                litLiveLoanEMI.Text = $"\u20B9{emi:N2}/mo";
            }
            else
            {
                litLiveLoanEMI.Text = "\u20B90.00/mo";
            }
        }

        protected void btnOpenPayEmiModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            LoadFundingAccounts();
            pnlPayEmiModal.Visible = true;
            updPayEmiModal.Update();
        }

        protected void btnCancelPayEmiModal_Click(object sender, EventArgs e)
        {
            pnlPayEmiModal.Visible = false;
            updPayEmiModal.Update();
        }

        protected void btnPayEMI_Click(object sender, EventArgs e)
        {
            cvPayEmiFundingAccount.IsValid = true;
            cvPayEmiFundingAccount.ErrorMessage = "";
            rfvPayEMIAmount.IsValid = true;
            revPayEMIAmount.IsValid = true;
            cvPayEMIAmount.IsValid = true;
            cvPayEMIAmount.ErrorMessage = "";
            cvPayEmiGeneralError.IsValid = true;
            cvPayEmiGeneralError.ErrorMessage = "";

            Page.Validate("PayEmiGroup");

            string selectedLoanIdStr = Session["SelectedLoanId"]?.ToString();
            if (string.IsNullOrEmpty(selectedLoanIdStr))
            {
                cvPayEmiGeneralError.ErrorMessage = "Please select an active loan card context first.";
                cvPayEmiGeneralError.IsValid = false;
                updPayEmiModal.Update();
                return;
            }

            string fundingIdStr = ddlFundingAccount.SelectedValue;
            string amountStr = txtPayEMIAmount.Text.Trim();
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int loanId = Convert.ToInt32(selectedLoanIdStr);

            // 1. Funding Account Check
            if (string.IsNullOrEmpty(fundingIdStr) || fundingIdStr == "0")
            {
                cvPayEmiFundingAccount.ErrorMessage = "Please select an active Checking or Savings funding account.";
                cvPayEmiFundingAccount.IsValid = false;
            }
            else if (int.TryParse(fundingIdStr, out int fundingAccId))
            {
                var accListResp = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                if (accListResp.Success && accListResp.Data != null)
                {
                    var acc = accListResp.Data.FirstOrDefault(a => a.AccountId == fundingAccId);
                    if (acc == null)
                    {
                        cvPayEmiFundingAccount.ErrorMessage = "The selected funding account was not found.";
                        cvPayEmiFundingAccount.IsValid = false;
                    }
                    else if (acc.AccountType == "Fixed Deposit")
                    {
                        cvPayEmiFundingAccount.ErrorMessage = "Fixed Deposit accounts cannot be used as funding sources.";
                        cvPayEmiFundingAccount.IsValid = false;
                    }
                    else if (acc.Status != "Active")
                    {
                        cvPayEmiFundingAccount.ErrorMessage = $"The selected funding account is {acc.Status}. Payment is prohibited.";
                        cvPayEmiFundingAccount.IsValid = false;
                    }
                }
            }

            // 2. Amount Check
            decimal amount = 0;
            if (string.IsNullOrEmpty(amountStr))
            {
                rfvPayEMIAmount.IsValid = false;
            }
            else if (!decimal.TryParse(amountStr, out amount) || amount <= 0)
            {
                cvPayEMIAmount.ErrorMessage = "Please enter a valid payment amount greater than \u20B90.00.";
                cvPayEMIAmount.IsValid = false;
            }

            // Fetch loan details to validate remaining balance
            var loanDetailsRes = ApiClient.GetAsync<LoanDto>($"loans/{loanId}", token).GetAwaiter().GetResult();
            if (!loanDetailsRes.Success || loanDetailsRes.Data == null)
            {
                cvPayEmiGeneralError.ErrorMessage = "Failed to retrieve loan details. Please try again.";
                cvPayEmiGeneralError.IsValid = false;
            }
            else if (amount > loanDetailsRes.Data.RemainingBalance)
            {
                cvPayEMIAmount.ErrorMessage = $"Payment amount cannot exceed the total remaining outstanding balance of \u20B9{loanDetailsRes.Data.RemainingBalance:N2}.";
                cvPayEMIAmount.IsValid = false;
            }

            if (!Page.IsValid || !cvPayEmiFundingAccount.IsValid || !rfvPayEMIAmount.IsValid || !revPayEMIAmount.IsValid || !cvPayEMIAmount.IsValid || !cvPayEmiGeneralError.IsValid)
            {
                updPayEmiModal.Update();
                return;
            }

            int fundingAccountId = Convert.ToInt32(fundingIdStr);
            var payload = new
            {
                AccountId = fundingAccountId,
                Amount = amount
            };

            var response = ApiClient.PostAsync<object, object>($"loans/{loanId}/pay-emi", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage($"EMI Repayment installment of \u20B9{amount:N2} processed successfully!");
                pnlPayEmiModal.Visible = false;
                LoadLoansList();
                LoadFundingAccounts();
                updLoansWorkspace.Update();
                updPayEmiModal.Update();
            }
            else
            {
                cvPayEmiGeneralError.ErrorMessage = response.Message ?? "Failed to process EMI repayment.";
                cvPayEmiGeneralError.IsValid = false;
                updPayEmiModal.Update();
            }
        }

        protected void btnApplyLoan_Click(object sender, EventArgs e)
        {
            // Reset all validator states
            cvApplyType.IsValid = true;
            cvApplyType.ErrorMessage = "";
            rfvApplyAmount.IsValid = true;
            revApplyAmount.IsValid = true;
            cvApplyAmount.IsValid = true;
            cvApplyAmount.ErrorMessage = "";
            cvApplyTenure.IsValid = true;
            cvApplyTenure.ErrorMessage = "";
            cvApplyDisbursementAccount.IsValid = true;
            cvApplyDisbursementAccount.ErrorMessage = "";
            cvApplyGeneralError.IsValid = true;
            cvApplyGeneralError.ErrorMessage = "";

            Page.Validate("ApplyLoanGroup");

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 1. Customer Profile & KYC Status Validations (Rule 5)
            var custResp = ApiClient.GetAsync<CustomerProfileDto>($"customers/{customerId}", token).GetAwaiter().GetResult();
            if (!custResp.Success || custResp.Data == null)
            {
                cvApplyGeneralError.ErrorMessage = "Unable to verify customer profile status. Please try again.";
                cvApplyGeneralError.IsValid = false;
            }
            else
            {
                var customer = custResp.Data;
                if (!customer.IsActive)
                {
                    cvApplyGeneralError.ErrorMessage = "Your customer profile is currently inactive or suspended. Loan application is prohibited.";
                    cvApplyGeneralError.IsValid = false;
                }
                if (customer.KYCStatus != "Verified")
                {
                    cvApplyGeneralError.ErrorMessage = $"KYC Verification required: Your current KYC status is '{customer.KYCStatus ?? "Pending"}'. Only KYC-verified customers can apply for loan facilities.";
                    cvApplyGeneralError.IsValid = false;
                }
            }

            // 2. Portfolio Caps & Concurrency Constraints (Rule 6)
            var loansHistoryResp = ApiClient.GetAsync<List<LoanDto>>($"loans/history/customer/{customerId}", token).GetAwaiter().GetResult();
            if (loansHistoryResp.Success && loansHistoryResp.Data != null)
            {
                int activeLoansCount = loansHistoryResp.Data.Count(l => l.Status == "Active" || l.Status == "Approved");
                bool hasPending = loansHistoryResp.Data.Any(l => l.Status == "Applied" || l.Status == "Pending");

                if (activeLoansCount >= 5)
                {
                    cvApplyGeneralError.ErrorMessage = $"You cannot apply for a new loan because you already have {activeLoansCount} active loans (maximum system limit is 5).";
                    cvApplyGeneralError.IsValid = false;
                }
                else if (hasPending)
                {
                    cvApplyGeneralError.ErrorMessage = "You already have a loan application under review. Multiple concurrent applications are prohibited.";
                    cvApplyGeneralError.IsValid = false;
                }
            }

            // 3. Facility Classification & Rate Rules (Rule 1)
            string type = ddlApplyType.SelectedValue;
            decimal rate = 10.50m;
            if (string.IsNullOrEmpty(type) || (type != "Personal" && type != "Vehicle" && type != "Education"))
            {
                cvApplyType.ErrorMessage = "Please select a valid facility classification product from the dropdown.";
                cvApplyType.IsValid = false;
            }
            else
            {
                if (type == "Vehicle") rate = 8.50m;
                else if (type == "Education") rate = 6.00m;
                else rate = 10.50m;
            }

            // 4. Principal Amount Rules (Rule 2)
            string amountStr = txtApplyAmount.Text.Trim();
            decimal amount = 0;
            if (string.IsNullOrEmpty(amountStr))
            {
                rfvApplyAmount.IsValid = false;
            }
            else if (!decimal.TryParse(amountStr, out amount) || amount <= 0)
            {
                cvApplyAmount.ErrorMessage = "Loan principal amount must be a valid positive numerical value greater than \u20B90.00.";
                cvApplyAmount.IsValid = false;
            }
            else if (amount < 10000m)
            {
                cvApplyAmount.ErrorMessage = "Minimum loan principal application amount is \u20B910,000.00.";
                cvApplyAmount.IsValid = false;
            }
            else if (amount > 5000000m)
            {
                cvApplyAmount.ErrorMessage = "Maximum loan principal application cap is \u20B95,000,000.00 (\u20B950 Lakhs).";
                cvApplyAmount.IsValid = false;
            }

            // 5. Tenure Period Rules (Rule 3)
            string tenureStr = ddlApplyTenure.SelectedValue;
            int tenureMonths = 0;
            if (string.IsNullOrEmpty(tenureStr) || !int.TryParse(tenureStr, out tenureMonths) || (tenureMonths != 12 && tenureMonths != 24 && tenureMonths != 36 && tenureMonths != 60))
            {
                cvApplyTenure.ErrorMessage = "Please select a permitted regulatory tenure duration (12, 24, 36, or 60 Months).";
                cvApplyTenure.IsValid = false;
            }

            // 6. Disbursement Destination Account Rules (Rule 4)
            string disbursementAccIdStr = ddlApplyDisbursementAccount.SelectedValue;
            int disbursementAccountId = 0;
            if (string.IsNullOrEmpty(disbursementAccIdStr) || !int.TryParse(disbursementAccIdStr, out disbursementAccountId) || disbursementAccountId <= 0)
            {
                cvApplyDisbursementAccount.ErrorMessage = "A valid disbursement destination account must be selected from the dropdown.";
                cvApplyDisbursementAccount.IsValid = false;
            }
            else
            {
                var accListResp = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                if (!accListResp.Success || accListResp.Data == null)
                {
                    cvApplyDisbursementAccount.ErrorMessage = "Unable to retrieve destination account details for validation.";
                    cvApplyDisbursementAccount.IsValid = false;
                }
                else
                {
                    var targetAcc = accListResp.Data.FirstOrDefault(a => a.AccountId == disbursementAccountId);
                    if (targetAcc == null)
                    {
                        cvApplyDisbursementAccount.ErrorMessage = "The selected destination account does not belong to your authenticated customer profile.";
                        cvApplyDisbursementAccount.IsValid = false;
                    }
                    else if (targetAcc.AccountType == "Fixed Deposit")
                    {
                        cvApplyDisbursementAccount.ErrorMessage = "Fixed Deposit accounts cannot be used as disbursement destinations. Please select a Savings or Checking account.";
                        cvApplyDisbursementAccount.IsValid = false;
                    }
                    else if (targetAcc.Status != "Active")
                    {
                        cvApplyDisbursementAccount.ErrorMessage = $"The selected destination account is {targetAcc.Status}. Loan disbursement is strictly prohibited for non-active accounts.";
                        cvApplyDisbursementAccount.IsValid = false;
                    }
                }
            }

            // Combined validity check
            if (!Page.IsValid || !cvApplyType.IsValid || !rfvApplyAmount.IsValid || !revApplyAmount.IsValid || !cvApplyAmount.IsValid || !cvApplyTenure.IsValid || !cvApplyDisbursementAccount.IsValid || !cvApplyGeneralError.IsValid)
            {
                updApplyLoanModal.Update();
                return;
            }

            // Call backend API
            var payload = new
            {
                CustomerId = customerId,
                BranchId = 1,
                LoanAmount = amount,
                InterestRate = rate,
                TenureMonths = tenureMonths,
                DisbursementAccountId = disbursementAccountId
            };

            var response = ApiClient.PostAsync<object, LoanResultResponse>("loans/apply", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage($"Loan application for \u20B9{amount:N2} ({type} Loan @ {rate:N2}% for {tenureMonths} Months) submitted successfully! Status: Pending Approval.");
                txtApplyAmount.Text = "10000";
                if (ddlApplyType.Items.Count > 0) ddlApplyType.SelectedIndex = 0;
                if (ddlApplyTenure.Items.Count > 0) ddlApplyTenure.SelectedIndex = 0;
                if (ddlApplyDisbursementAccount.Items.Count > 0) ddlApplyDisbursementAccount.SelectedIndex = 0;

                // Close modal via C# Visible property
                pnlApplyLoanModal.Visible = false;

                LoadLoansList();
                LoadApplyDisbursementAccounts();
                updLoansWorkspace.Update();
                updApplyLoanModal.Update();
            }
            else
            {
                cvApplyGeneralError.ErrorMessage = response.Message ?? "Failed to submit loan application.";
                cvApplyGeneralError.IsValid = false;
                updApplyLoanModal.Update();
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

    public class LoanDisplayItem
    {
        public int LoanId { get; set; }
        public string LoanType { get; set; }
        public decimal OriginalAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MonthlyEMI { get; set; }
        public string Status { get; set; }
        public bool IsSelected { get; set; }
        public DateTime AppliedDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
    }

    public class EmiScheduleItem
    {
        public int EMIId { get; set; }
        public int EMINumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal EMIAmount { get; set; }
        public string Status { get; set; }
        public DateTime? PaidDate { get; set; }
    }
}