using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;
using banking_frontend.Helpers;

namespace banking_frontend.Admin
{
    public partial class CustomerRequests : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // 1. Guard against non-admin and unauthenticated sessions
            if (Session["Token"] == null)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            string userRole = Session["UserRole"]?.ToString();
            if (userRole != "Admin")
            {
                Session.Clear();
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                ddlSortOrder.Items.Clear();
                ddlSortOrder.Items.Add(new ListItem("Newest First", "Newest"));
                ddlSortOrder.Items.Add(new ListItem("Oldest First", "Oldest"));
                ddlSortOrder.Items.Add(new ListItem("High Priority", "Priority"));

                Session["SelectedRequestId"] = null;
                Session["ActiveRequestCategory"] = "All";
                txtSearchKey.Text = "";
                ddlSortOrder.SelectedValue = "Newest";

                LoadPendingRequestsList();
            }
        }

        private void LoadPendingRequestsList()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string token = Session["Token"].ToString();
            var response = ApiClient.GetAsync<List<RequestModel>>("admin/requests", token).GetAwaiter().GetResult();

            List<RequestModel> allRequests = response.Data ?? new List<RequestModel>();

            // Calculate Metrics
            int totalPending = allRequests.Count;
            int receivedToday = allRequests.Count(x => x.SubmittedDate.Date == DateTime.Today);
            int highPriority = allRequests.Count(x => x.Priority == "High");

            string oldestStr = "N/A";
            if (allRequests.Count > 0)
            {
                var oldestDate = allRequests.Min(x => x.SubmittedDate);
                var days = (DateTime.UtcNow - oldestDate).Days;
                oldestStr = days <= 0 ? "Today" : $"{days} Days";
            }

            litSumTotal.Text = totalPending.ToString();
            litSumToday.Text = receivedToday.ToString();
            litSumOldest.Text = oldestStr;
            litSumHigh.Text = highPriority.ToString();

            // Set tile counters
            litCountKyc.Text = allRequests.Count(x => x.RequestType == "KYC").ToString();
            litCountLoans.Text = allRequests.Count(x => x.RequestType == "Loan").ToString();
            litCountCards.Text = allRequests.Count(x => x.RequestType == "Card" || x.RequestType == "Credit Card" || x.RequestType == "Credit Facility").ToString();
            litCountReplace.Text = allRequests.Count(x => x.RequestType == "Card Replacement").ToString();
            litCountUnblock.Text = allRequests.Count(x => x.RequestType == "Card Unblock").ToString();
            litCountUnfreeze.Text = allRequests.Count(x => x.RequestType == "Account Unfreeze").ToString();
            litCountClosure.Text = allRequests.Count(x => x.RequestType == "Account Closure").ToString();

            // Apply Filters
            string activeCat = Session["ActiveRequestCategory"]?.ToString() ?? "All";
            var filtered = allRequests.AsQueryable();

            if (activeCat != "All")
            {
                if (activeCat == "Account")
                {
                    filtered = filtered.Where(x => x.RequestType == "Account Unfreeze" || x.RequestType == "Account Closure");
                }
                else if (activeCat == "Card")
                {
                    filtered = filtered.Where(x => x.RequestType == "Card" || x.RequestType == "Card Replacement" || x.RequestType == "Card Unblock" || x.RequestType == "Credit Card" || x.RequestType == "Credit Facility");
                }
                else
                {
                    filtered = filtered.Where(x => x.RequestType == activeCat);
                }
            }

            // Apply Search keyword
            string search = txtSearchKey.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                filtered = filtered.Where(x =>
                    x.CustomerName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.CustomerNumber.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.RequestId.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                );
            }

            // Apply Sort Order
            string sort = ddlSortOrder.SelectedValue;
            List<RequestModel> sortedList;
            if (sort == "Oldest")
            {
                sortedList = filtered.OrderBy(x => x.SubmittedDate).ToList();
            }
            else if (sort == "Priority")
            {
                sortedList = filtered.OrderByDescending(x => x.Priority == "High").ThenByDescending(x => x.SubmittedDate).ToList();
            }
            else // Default Newest
            {
                sortedList = filtered.OrderByDescending(x => x.SubmittedDate).ToList();
            }

            rptRequests.DataSource = sortedList;
            rptRequests.DataBind();

            phEmptyRequestsList.Visible = sortedList.Count == 0;

            // Update details panel context
            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (!string.IsNullOrEmpty(selectedId))
            {
                var current = sortedList.FirstOrDefault(x => x.RequestId == selectedId);
                if (current != null)
                {
                    BindSelectedRequestDetails(current);
                }
                else
                {
                    ClearSelection();
                }
            }
            else
            {
                ClearSelection();
            }
        }

        private void BindSelectedRequestDetails(RequestModel req)
        {
            phNoSelection.Visible = false;
            phSelectionDetails.Visible = true;

            // Details labels
            litDetType.Text = $"{req.RequestType} REQUEST";
            litDetName.Text = req.CustomerName;
            litDetId.Text = req.RequestId;

            // Reset Sub Placeholders
            phKycDetails.Visible = false;
            phLoanDetails.Visible = false;
            phCardDetails.Visible = false;
            phReplaceDetails.Visible = false;
            phUnblockDetails.Visible = false;
            phUnfreezeDetails.Visible = false;
            phClosureDetails.Visible = false;
            phCreditFacilityDetails.Visible = false;
            phCreditCardDetails.Visible = false;

            // Reset decision panels to defaults
            pnlStandardDecision.Visible = true;
            pnlKycAccountDecision.Visible = false;

            var details = req.Details;
            if (details == null) return;

            if (string.Equals(req.RequestType, "KYC", StringComparison.OrdinalIgnoreCase))
            {
                phKycDetails.Visible = true;
                litKycCustNo.Text = details.GetValue("customerNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycDOB.Text = details.GetValue("dob", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycEmail.Text = details.GetValue("email", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycPhone.Text = details.GetValue("phone", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycType.Text = details.GetValue("customerType", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycStatus.Text = details.GetValue("kycStatus", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Pending";

                litKycAppNo.Text = details.GetValue("applicationNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycAccType.Text = details.GetValue("requestedAccountType", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycDeposit.Text = Convert.ToDecimal(details.GetValue("initialDeposit", StringComparison.OrdinalIgnoreCase) ?? 0).ToString("C");
                litKycAccStatus.Text = details.GetValue("accountStatus", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Pending";

                litKycPan.Text = details.GetValue("panNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycAadhaar.Text = details.GetValue("aadhaarNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycDL.Text = details.GetValue("drivingLicenceNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litKycPassport.Text = details.GetValue("passportNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";

                pnlStandardDecision.Visible = false;
                pnlKycAccountDecision.Visible = true;

                string kycStatus = details.GetValue("kycStatus", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Pending";
                string accStatus = details.GetValue("accountStatus", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Pending";

                // Setup KYC Stage
                if (kycStatus == "Pending")
                {
                    phKycActionPending.Visible = true;
                    phKycActionCompleted.Visible = false;
                }
                else
                {
                    phKycActionPending.Visible = false;
                    phKycActionCompleted.Visible = true;
                    lblKycStatusBadge.Text = kycStatus.ToUpper();
                    if (kycStatus == "Approved")
                    {
                        lblKycStatusBadge.Style["color"] = "var(--accent-success)";
                    }
                    else
                    {
                        lblKycStatusBadge.Style["color"] = "var(--accent-danger)";
                    }
                }

                // Setup Account Stage
                if (kycStatus != "Approved")
                {
                    phAccountActionLocked.Visible = true;
                    phAccountActionEligible.Visible = false;
                    phAccountActionCompleted.Visible = false;
                }
                else
                {
                    phAccountActionLocked.Visible = false;
                    if (accStatus == "Pending")
                    {
                        phAccountActionEligible.Visible = true;
                        phAccountActionCompleted.Visible = false;
                    }
                    else
                    {
                        phAccountActionEligible.Visible = false;
                        phAccountActionCompleted.Visible = true;
                        lblAccountStatusBadge.Text = accStatus.ToUpper();
                        if (accStatus == "Approved")
                        {
                            lblAccountStatusBadge.Style["color"] = "var(--accent-success)";
                        }
                        else
                        {
                            lblAccountStatusBadge.Style["color"] = "var(--accent-danger)";
                        }
                    }
                }
            }
            else if (string.Equals(req.RequestType, "Loan", StringComparison.OrdinalIgnoreCase))
            {
                phLoanDetails.Visible = true;
                decimal loanAmt = Convert.ToDecimal(details.GetValue("loanAmount", StringComparison.OrdinalIgnoreCase) ?? 0);
                decimal rate = Convert.ToDecimal(details.GetValue("interestRate", StringComparison.OrdinalIgnoreCase) ?? 0);
                int tenure = Convert.ToInt32(details.GetValue("tenureMonths", StringComparison.OrdinalIgnoreCase) ?? 0);

                litLoanAmt.Text = $"\u20B9{loanAmt:N2}";
                litLoanRate.Text = $"{rate:N2}%";
                litLoanTenure.Text = tenure.ToString();
                litLoanCustNo.Text = details.GetValue("customerNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";

                var appliedDateVal = details.GetValue("appliedDate", StringComparison.OrdinalIgnoreCase);
                litLoanDate.Text = appliedDateVal != null ? Convert.ToDateTime(appliedDateVal).ToString("yyyy-MM-dd HH:mm") : "N/A";
                litLoanBranch.Text = details.GetValue("branchName", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";

                // EMI Calculation
                double monthlyRate = (double)(rate / 12 / 100);
                double emi = 0;
                if (monthlyRate > 0)
                {
                    emi = (double)loanAmt * monthlyRate * Math.Pow(1 + monthlyRate, tenure) / (Math.Pow(1 + monthlyRate, tenure) - 1);
                }
                else if (tenure > 0)
                {
                    emi = (double)loanAmt / tenure;
                }
                litLoanEMI.Text = $"{emi:N2}";
            }
            else if (string.Equals(req.RequestType, "Card", StringComparison.OrdinalIgnoreCase))
            {
                phCardDetails.Visible = true;
                litCardClass.Text = req.SummaryText;
                litCardLimit.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("dailyLimit", StringComparison.OrdinalIgnoreCase) ?? 5000):N2}";
                litCardAccNo.Text = details.GetValue("accountNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litCardHolder.Text = details.GetValue("cardHolderName", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litCardMasked.Text = details.GetValue("cardNumberMasked", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";

                var issuedDateVal = details.GetValue("issuedDate", StringComparison.OrdinalIgnoreCase);
                litCardDate.Text = issuedDateVal != null ? Convert.ToDateTime(issuedDateVal).ToString("yyyy-MM-dd HH:mm") : "N/A";
            }
            else if (string.Equals(req.RequestType, "Card Replacement", StringComparison.OrdinalIgnoreCase))
            {
                phReplaceDetails.Visible = true;
                litRepOldCard.Text = details.GetValue("cardNumberMasked", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litRepReason.Text = details.GetValue("replacementReason", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Lost / Damaged / Defective card";
                litRepHolder.Text = details.GetValue("cardHolderName", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litRepAcc.Text = details.GetValue("accountNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
            }
            else if (string.Equals(req.RequestType, "Card Unblock", StringComparison.OrdinalIgnoreCase))
            {
                phUnblockDetails.Visible = true;
                litUnbCard.Text = details.GetValue("cardNumberMasked", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litUnbLimit.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("dailyLimit", StringComparison.OrdinalIgnoreCase) ?? 5000):N2}";
                litUnbReason.Text = details.GetValue("blockedReason", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "Suspended / Temp Block";
                litUnbHolder.Text = details.GetValue("cardHolderName", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
            }
            else if (string.Equals(req.RequestType, "Account Unfreeze", StringComparison.OrdinalIgnoreCase))
            {
                phUnfreezeDetails.Visible = true;
                litUnfAccNo.Text = details.GetValue("accountNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litUnfBalance.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("balance", StringComparison.OrdinalIgnoreCase) ?? 0):N2}";
                litUnfType.Text = $"{details.GetValue("accountType", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A"} Account";
                litUnfMin.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("minimumBalance", StringComparison.OrdinalIgnoreCase) ?? 0):N2}";
            }
            else if (string.Equals(req.RequestType, "Account Closure", StringComparison.OrdinalIgnoreCase))
            {
                phClosureDetails.Visible = true;
                litCloAccNo.Text = details.GetValue("accountNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litCloBalance.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("balance", StringComparison.OrdinalIgnoreCase) ?? 0):N2}";
                litCloCards.Text = details.GetValue("linkedCardsCount", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "0";
                litCloType.Text = $"{details.GetValue("accountType", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A"} Account";
            }
            else if (string.Equals(req.RequestType, "Credit Facility", StringComparison.OrdinalIgnoreCase))
            {
                phCreditFacilityDetails.Visible = true;
                litFacLimit.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("requestedLimit", StringComparison.OrdinalIgnoreCase) ?? 0):N2}";
                litFacEmployment.Text = details.GetValue("employment", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litFacIncome.Text = $"\u20B9{Convert.ToDecimal(details.GetValue("income", StringComparison.OrdinalIgnoreCase) ?? 0):N2}";
                litFacSource.Text = details.GetValue("sourceOfIncome", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litFacCustNo.Text = details.GetValue("customerNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litFacPurpose.Text = details.GetValue("purpose", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
            }
            else if (string.Equals(req.RequestType, "Credit Card", StringComparison.OrdinalIgnoreCase))
            {
                phCreditCardDetails.Visible = true;
                litCcCustNo.Text = details.GetValue("customerNumber", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";
                litCcFacilityId.Text = details.GetValue("facilityId", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "N/A";

                var appliedDateVal = details.GetValue("appliedDate", StringComparison.OrdinalIgnoreCase);
                litCcDate.Text = appliedDateVal != null ? Convert.ToDateTime(appliedDateVal).ToString("yyyy-MM-dd HH:mm") : "N/A";
            }
        }

        private void ClearSelection()
        {
            Session["SelectedRequestId"] = null;
            phNoSelection.Visible = true;
            phSelectionDetails.Visible = false;
            txtDecisionRemarks.Text = "";
        }

        protected void FilterTile_Click(object sender, EventArgs e)
        {
            var btn = (LinkButton)sender;
            string category = btn.CommandArgument;
            Session["ActiveRequestCategory"] = category;

            // Sync Category Tabs
            ResetTabButtonsActiveCss();
            if (category == "KYC") btnTabKYC.CssClass = "tab-btn active-tab";
            else if (category == "Loan") btnTabLoans.CssClass = "tab-btn active-tab";
            else if (category == "Card" || category == "Card Replacement" || category == "Card Unblock" || category == "Credit Card" || category == "Credit Facility") btnTabCards.CssClass = "tab-btn active-tab";
            else if (category == "Account Unfreeze" || category == "Account Closure") btnTabAccounts.CssClass = "tab-btn active-tab";

            LoadPendingRequestsList();
        }

        protected void TabSelector_Click(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            string category = btn.CommandArgument;
            Session["ActiveRequestCategory"] = category;

            ResetTabButtonsActiveCss();
            btn.CssClass = "tab-btn active-tab";

            LoadPendingRequestsList();
        }

        private void ResetTabButtonsActiveCss()
        {
            btnTabAll.CssClass = "tab-btn";
            btnTabKYC.CssClass = "tab-btn";
            btnTabLoans.CssClass = "tab-btn";
            btnTabCards.CssClass = "tab-btn";
            btnTabAccounts.CssClass = "tab-btn";
        }

        protected void txtSearchKey_TextChanged(object sender, EventArgs e)
        {
            LoadPendingRequestsList();
        }

        protected void ddlSortOrder_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadPendingRequestsList();
        }

        protected void rptRequests_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectRequest")
            {
                Session["SelectedRequestId"] = e.CommandArgument.ToString();
                LoadPendingRequestsList();
            }
        }

        protected void btnApprove_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId)) return;

            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"admin/requests/{selectedId}/approve", new { }, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ClearSelection();
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Request successfully APPROVED. Database records updated and audit log inserted.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to approve the request.";
            }
        }

        protected void btnReject_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId)) return;

            string remarks = txtDecisionRemarks.Text.Trim();
            if (string.IsNullOrEmpty(remarks))
            {
                if (selectedId.StartsWith("LOAN_"))
                {
                    remarks = "Loan eligibility and credit criteria not met. Application rejected by administrator.";
                }
                else if (selectedId.StartsWith("CARD_") || selectedId.StartsWith("REPLACE_") || selectedId.StartsWith("UNBLOCK_"))
                {
                    remarks = "Card facility criteria not met. Request rejected by administrator.";
                }
                else if (selectedId.StartsWith("UNFREEZE_") || selectedId.StartsWith("CLOSE_") || selectedId.StartsWith("CLOSURE_"))
                {
                    remarks = "Account service criteria not met. Request rejected by administrator.";
                }
                else if (selectedId.StartsWith("FACILITY_") || selectedId.StartsWith("FAC_") || selectedId.StartsWith("CCAPP_") || selectedId.StartsWith("CC_"))
                {
                    remarks = "Credit facility evaluation criteria not met. Request rejected by administrator.";
                }
                else
                {
                    remarks = "Application criteria not met. Rejected by administrator.";
                }
            }

            string token = Session["Token"].ToString();
            var payload = new { Reason = remarks };

            var response = ApiClient.PostAsync<object, object>($"admin/requests/{selectedId}/reject", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ClearSelection();
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Request successfully REJECTED. System state updated.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to reject the request.";
            }
        }

        protected void btnApproveKyc_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId) || !selectedId.StartsWith("KYC_")) return;

            int appId = Convert.ToInt32(selectedId.Substring(4));
            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"admin/requests/kyc/{appId}/approve", new { }, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "KYC status successfully approved.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to approve KYC.";
            }
        }

        protected void btnRejectKyc_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId) || !selectedId.StartsWith("KYC_")) return;

            int appId = Convert.ToInt32(selectedId.Substring(4));
            string remarks = txtDecisionRemarks.Text.Trim();
            if (string.IsNullOrEmpty(remarks))
            {
                remarks = "KYC documentation verification failed or incomplete. Rejected by administrator.";
            }

            string token = Session["Token"].ToString();
            var payload = new { Reason = remarks };

            var response = ApiClient.PostAsync<object, object>($"admin/requests/kyc/{appId}/reject", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ClearSelection();
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "KYC status successfully rejected.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to reject KYC.";
            }
        }

        protected void btnApproveAccount_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId) || !selectedId.StartsWith("KYC_")) return;

            int appId = Convert.ToInt32(selectedId.Substring(4));
            string token = Session["Token"].ToString();

            var response = ApiClient.PostAsync<object, object>($"admin/requests/account/{appId}/approve", new { }, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ClearSelection();
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Account opening application successfully approved, active bank account created and initial deposit credited.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to approve account opening.";
            }
        }

        protected void btnRejectAccount_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string selectedId = Session["SelectedRequestId"]?.ToString();
            if (string.IsNullOrEmpty(selectedId) || !selectedId.StartsWith("KYC_")) return;

            int appId = Convert.ToInt32(selectedId.Substring(4));
            string remarks = txtDecisionRemarks.Text.Trim();
            if (string.IsNullOrEmpty(remarks))
            {
                remarks = "Account opening criteria not met. Rejected by administrator.";
            }

            string token = Session["Token"].ToString();
            var payload = new { Reason = remarks };

            var response = ApiClient.PostAsync<object, object>($"admin/requests/account/{appId}/reject", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ClearSelection();
                LoadPendingRequestsList();
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Account opening application successfully rejected.";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to reject account opening.";
            }
        }

        public class RequestModel
        {
            public string RequestId { get; set; }
            public string RequestType { get; set; }
            public string CustomerName { get; set; }
            public string CustomerNumber { get; set; }
            public decimal? Amount { get; set; }
            public string SummaryText { get; set; }
            public DateTime SubmittedDate { get; set; }
            public string Priority { get; set; }
            public JObject Details { get; set; }
        }
    }
}