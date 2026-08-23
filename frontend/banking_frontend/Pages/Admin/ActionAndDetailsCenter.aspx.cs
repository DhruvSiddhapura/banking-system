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
    public partial class ActionAndDetailsCenter : System.Web.UI.Page
    {
        public string SelectedEntity
        {
            get { return Session["AdminSelectedEntity"]?.ToString() ?? "Customer"; }
            set { Session["AdminSelectedEntity"] = value; }
        }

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
                SelectedEntity = "Customer";
                Session["AdminSelectedRecordId"] = null;
                txtSearchKey.Text = "";

                ResetSegmentButtonsActiveCss();
                btnSelCustomer.CssClass = "segment-btn active-segment";

                BindFilters();
                LoadEntitySummary();
                LoadRecordsList();
            }
        }

        protected void EntitySelector_Click(object sender, EventArgs e)
        {
            var btn = (LinkButton)sender;
            string entity = btn.CommandArgument;
            SelectedEntity = entity;
            Session["AdminSelectedRecordId"] = null;
            txtSearchKey.Text = "";

            ResetSegmentButtonsActiveCss();
            btn.CssClass = "segment-btn active-segment";

            BindFilters();
            LoadEntitySummary();
            LoadRecordsList();
            phNoSelection.Visible = true;
            phSelectionDetails.Visible = false;
        }

        private void ResetSegmentButtonsActiveCss()
        {
            btnSelCustomer.CssClass = "segment-btn";
            btnSelAccount.CssClass = "segment-btn";
            btnSelCard.CssClass = "segment-btn";
            btnSelLoan.CssClass = "segment-btn";
            btnSelFD.CssClass = "segment-btn";
            btnSelBeneficiary.CssClass = "segment-btn";
            btnSelTransaction.CssClass = "segment-btn";
            btnSelUser.CssClass = "segment-btn";
        }

        private void BindFilters()
        {
            ddlFilter1.Items.Clear();
            ddlFilter2.Items.Clear();
            divFilter2.Visible = true;

            ddlFilter1.Items.Add(new ListItem("All Statuses", "All"));
            ddlFilter2.Items.Add(new ListItem("All Types", "All"));

            if (SelectedEntity == "Customer")
            {
                ddlFilter1.Items.Add(new ListItem("Active Status Only", "Active"));
                ddlFilter1.Items.Add(new ListItem("Inactive Status Only", "Inactive"));

                ddlFilter2.Items.Clear();
                ddlFilter2.Items.Add(new ListItem("All KYC Statuses", "All"));
                ddlFilter2.Items.Add(new ListItem("Verified KYC", "Verified"));
                ddlFilter2.Items.Add(new ListItem("Pending KYC", "Pending"));
                ddlFilter2.Items.Add(new ListItem("Rejected KYC", "Rejected"));
            }
            else if (SelectedEntity == "Account")
            {
                ddlFilter1.Items.Add(new ListItem("Active Accounts", "Active"));
                ddlFilter1.Items.Add(new ListItem("Frozen Accounts", "Frozen"));
                ddlFilter1.Items.Add(new ListItem("Closed Accounts", "Closed"));

                ddlFilter2.Items.Clear();
                ddlFilter2.Items.Add(new ListItem("All Account Types", "All"));
                ddlFilter2.Items.Add(new ListItem("Savings Portfolio", "Savings"));
                ddlFilter2.Items.Add(new ListItem("Current Portfolio", "Current"));
            }
            else if (SelectedEntity == "Card")
            {
                ddlFilter1.Items.Add(new ListItem("Active Cards", "Active"));
                ddlFilter1.Items.Add(new ListItem("Blocked Cards", "Blocked"));
                ddlFilter1.Items.Add(new ListItem("Expired Cards", "Expired"));
                ddlFilter1.Items.Add(new ListItem("Replaced Cards", "Replaced"));

                divFilter2.Visible = false;
            }
            else if (SelectedEntity == "Loan")
            {
                ddlFilter1.Items.Add(new ListItem("Applied / Pending", "Applied"));
                ddlFilter1.Items.Add(new ListItem("Active Loans", "Active"));
                ddlFilter1.Items.Add(new ListItem("Closed Loans", "Closed"));
                ddlFilter1.Items.Add(new ListItem("Rejected Loans", "Rejected"));

                divFilter2.Visible = false;
            }
            else if (SelectedEntity == "FD")
            {
                ddlFilter1.Items.Add(new ListItem("Active Deposits", "Active"));
                ddlFilter1.Items.Add(new ListItem("Matured Deposits", "Matured"));
                ddlFilter1.Items.Add(new ListItem("Closed Deposits", "Closed"));

                divFilter2.Visible = false;
            }
            else if (SelectedEntity == "Transaction")
            {
                ddlFilter1.Items.Add(new ListItem("Successful Ledger", "Success"));
                ddlFilter1.Items.Add(new ListItem("Failed Ledger", "Failed"));
                ddlFilter1.Items.Add(new ListItem("Reversed Ledger", "Reversed"));

                ddlFilter2.Items.Clear();
                ddlFilter2.Items.Add(new ListItem("All Transfers", "All"));
                ddlFilter2.Items.Add(new ListItem("Deposits Only", "Deposit"));
                ddlFilter2.Items.Add(new ListItem("Withdrawals Only", "Withdraw"));
                ddlFilter2.Items.Add(new ListItem("Transfers Only", "Transfer"));
            }
            else if (SelectedEntity == "User")
            {
                ddlFilter1.Items.Add(new ListItem("Active Logins Only", "Active"));
                ddlFilter1.Items.Add(new ListItem("Inactive Logins Only", "Inactive"));
                ddlFilter1.Items.Add(new ListItem("Locked Logins Only", "Locked"));

                ddlFilter2.Items.Clear();
                ddlFilter2.Items.Add(new ListItem("All Roles", "All"));
                ddlFilter2.Items.Add(new ListItem("Administrators", "Admin"));
                ddlFilter2.Items.Add(new ListItem("Customers", "Customer"));
                ddlFilter2.Items.Add(new ListItem("Auditors", "Auditor"));
                ddlFilter2.Items.Add(new ListItem("Tellers", "Teller"));
            }
            else if (SelectedEntity == "Beneficiary")
            {
                ddlFilter1.Items.Add(new ListItem("Active Beneficiaries", "Active"));
                ddlFilter1.Items.Add(new ListItem("Inactive Beneficiaries", "Inactive"));

                divFilter2.Visible = false;
            }

            txtSearchKey.Attributes["placeholder"] = $"Search by {SelectedEntity} info...";
        }

        private void LoadEntitySummary()
        {
            string token = Session["Token"].ToString();
            litScopeTitle.Text = SelectedEntity + "s";

            var response = ApiClient.GetAsync<JObject>($"admin/summary/{SelectedEntity}", token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                var data = response.Data;

                if (SelectedEntity == "Customer")
                {
                    litSumLabel1.Text = "Total Customers"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Customers"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Inactive Customers"; litSumVal3.Text = data["inactive"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Verified KYC"; litSumVal4.Text = data["verifiedKYC"]?.ToString() ?? "0";
                    litSumLabel5.Text = "Pending KYC"; litSumVal5.Text = data["pendingKYC"]?.ToString() ?? "0";
                }
                else if (SelectedEntity == "Account")
                {
                    litSumLabel1.Text = "Total Accounts"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Savings Accounts"; litSumVal2.Text = data["savings"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Current Accounts"; litSumVal3.Text = data["current"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Frozen Status"; litSumVal4.Text = data["frozen"]?.ToString() ?? "0";
                    litSumLabel5.Text = "Closed Status"; litSumVal5.Text = data["closed"]?.ToString() ?? "0";
                }
                else if (SelectedEntity == "Card")
                {
                    litSumLabel1.Text = "Total Cards"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Cards"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Blocked Cards"; litSumVal3.Text = data["blocked"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Expired Cards"; litSumVal4.Text = data["expired"]?.ToString() ?? "0";
                    litSumLabel5.Text = "Replaced Cards"; litSumVal5.Text = data["replaced"]?.ToString() ?? "0";
                }
                else if (SelectedEntity == "Loan")
                {
                    litSumLabel1.Text = "Total Loans"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Portfolios"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Pending Approvals"; litSumVal3.Text = data["pendingApproval"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Closed Portfolios"; litSumVal4.Text = data["closed"]?.ToString() ?? "0";
                    litSumLabel5.Text = "Rejected Portfolios"; litSumVal5.Text = data["rejected"]?.ToString() ?? "0";
                }
                else if (SelectedEntity == "FD")
                {
                    litSumLabel1.Text = "Total Deposit Accounts"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Deposits"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Matured Deposits"; litSumVal3.Text = data["matured"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Closed Deposits"; litSumVal4.Text = data["closed"]?.ToString() ?? "0";
                    litSumLabel5.Text = "-"; litSumVal5.Text = "-";
                }
                else if (SelectedEntity == "Transaction")
                {
                    litSumLabel1.Text = "Total Ledger Count"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Successful Today"; litSumVal2.Text = data["todaySuccess"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Success Ledger"; litSumVal3.Text = data["success"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Failed Ledger"; litSumVal4.Text = data["failed"]?.ToString() ?? "0";
                    litSumLabel5.Text = "Reversed Ledger"; litSumVal5.Text = data["reversed"]?.ToString() ?? "0";
                }
                else if (SelectedEntity == "User")
                {
                    litSumLabel1.Text = "Total Logins"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Logins"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Locked Logins"; litSumVal3.Text = data["locked"]?.ToString() ?? "0";
                    litSumLabel4.Text = "Inactive Logins"; litSumVal4.Text = data["inactive"]?.ToString() ?? "0";
                    litSumLabel5.Text = "-"; litSumVal5.Text = "-";
                }
                else if (SelectedEntity == "Beneficiary")
                {
                    litSumLabel1.Text = "Total Beneficiaries"; litSumVal1.Text = data["total"]?.ToString() ?? "0";
                    litSumLabel2.Text = "Active Links"; litSumVal2.Text = data["active"]?.ToString() ?? "0";
                    litSumLabel3.Text = "Inactive Links"; litSumVal3.Text = data["inactive"]?.ToString() ?? "0";
                    litSumLabel4.Text = "-"; litSumVal4.Text = "-";
                    litSumLabel5.Text = "-"; litSumVal5.Text = "-";
                }
            }

            UpdateSummaryCardsVisibility();
        }

        private void UpdateSummaryCardsVisibility()
        {
            pnlCard1.Visible = (litSumLabel1.Text != "-");
            pnlCard2.Visible = (litSumLabel2.Text != "-");
            pnlCard3.Visible = (litSumLabel3.Text != "-");
            pnlCard4.Visible = (litSumLabel4.Text != "-");
            pnlCard5.Visible = (litSumLabel5.Text != "-");
        }

        private void LoadRecordsList()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string token = Session["Token"].ToString();
            string search = txtSearchKey.Text.Trim();
            string f1 = ddlFilter1.SelectedValue;
            string f2 = ddlFilter2.SelectedValue;

            var items = new List<object>();

            if (SelectedEntity == "Customer")
            {
                var res = ApiClient.GetAsync<List<CustomerDto>>("customers", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<CustomerDto>();

                // Client-side mapping & filter
                var filtered = list.AsQueryable();
                if (f1 == "Active") filtered = filtered.Where(x => x.IsActive);
                else if (f1 == "Inactive") filtered = filtered.Where(x => !x.IsActive);

                if (f2 != "All") filtered = filtered.Where(x => x.KYCStatus == f2);

                if (!string.IsNullOrEmpty(search))
                {
                    filtered = filtered.Where(x =>
                        x.FirstName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        x.LastName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        x.CustomerNumber.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        x.Email.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    );
                }

                items = filtered.Select(x => (object)new
                {
                    Id = x.CustomerId,
                    Name = $"{x.FirstName} {x.LastName}",
                    BadgeText = x.KYCStatus + " KYC",
                    StatusClass = x.KYCStatus == "Verified" ? "verified" : (x.KYCStatus == "Pending" ? "pending" : "danger"),
                    SubText1 = x.CustomerNumber,
                    SubText2 = x.Email,
                    MetricText = x.Phone,
                    BalanceText = "",
                    StatusLabel = x.IsActive ? "Active" : "Inactive"
                }).ToList();
            }
            else if (SelectedEntity == "Account")
            {
                var res = ApiClient.GetAsync<List<AccountDto>>($"admin/accounts?status={f1}&type={f2}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<AccountDto>();

                items = list.Select(x => (object)new
                {
                    Id = x.AccountId,
                    Name = $"Account {x.AccountNumber}",
                    BadgeText = x.Status,
                    StatusClass = x.Status.ToLower(),
                    SubText1 = x.AccountType,
                    SubText2 = x.OwnerName,
                    MetricText = x.OpenedDate.ToString("yyyy-MM-dd"),
                    BalanceText = $"\u20B9{x.Balance:N2}",
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "Card")
            {
                var res = ApiClient.GetAsync<List<CardDto>>($"admin/cards?status={f1}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<CardDto>();

                items = list.Select(x => (object)new
                {
                    Id = x.CardId,
                    Name = $"Card {x.CardNumberMasked}",
                    BadgeText = x.Status,
                    StatusClass = x.Status.ToLower(),
                    SubText1 = x.CardHolderName,
                    SubText2 = x.AccountNumber,
                    MetricText = x.ExpiryDate.ToString("MM/yy"),
                    BalanceText = $"Limit: \u20B9{x.DailyLimit:N0}",
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "Loan")
            {
                var res = ApiClient.GetAsync<List<LoanDto>>($"admin/loans?status={f1}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<LoanDto>();

                items = list.Select(x => (object)new
                {
                    Id = x.LoanId,
                    Name = x.BorrowerName,
                    BadgeText = x.Status,
                    StatusClass = x.Status.ToLower(),
                    SubText1 = $"\u20B9{x.LoanAmount:N2}",
                    SubText2 = x.InterestRate.ToString("0.00"),
                    MetricText = x.AppliedDate.ToString("yyyy-MM-dd"),
                    BalanceText = $"\u20B9{x.RemainingBalance:N2}",
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "FD")
            {
                var res = ApiClient.GetAsync<List<FDDto>>($"admin/fds?status={f1}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<FDDto>();

                items = list.Select(x => (object)new
                {
                    Id = x.FDId,
                    Name = x.CustomerName,
                    BadgeText = x.Status,
                    StatusClass = x.Status.ToLower(),
                    SubText1 = $"\u20B9{x.PrincipalAmount:N2}",
                    SubText2 = x.InterestRate.ToString("0.00"),
                    MetricText = x.MaturityDate.ToString("yyyy-MM-dd"),
                    BalanceText = $"\u20B9{x.MaturityAmount:N2}",
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "Transaction")
            {
                var res = ApiClient.GetAsync<List<TransactionDto>>($"admin/transactions?type={f2}&status={f1}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<TransactionDto>();

                items = list.Select(x => (object)new
                {
                    Id = x.TransactionId,
                    Name = x.TransactionNumber,
                    BadgeText = x.Status,
                    StatusClass = x.Status.ToLower(),
                    SubText1 = x.TransactionType,
                    SubText2 = x.TransactionType == "Transfer" ? $"{x.FromAccountNumber} -> {x.ToAccountNumber}" : (x.TransactionType == "Deposit" ? x.ToAccountNumber : x.FromAccountNumber),
                    MetricText = x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    BalanceText = $"\u20B9{x.Amount:N2}",
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "User")
            {
                var res = ApiClient.GetAsync<List<UserDto>>($"admin/users?role={f2}&search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<UserDto>();

                var filtered = list.AsQueryable();
                if (f1 == "Active") filtered = filtered.Where(x => x.IsActive);
                else if (f1 == "Inactive") filtered = filtered.Where(x => !x.IsActive);
                else if (f1 == "Locked") filtered = filtered.Where(x => x.IsLocked);

                items = filtered.Select(x => (object)new
                {
                    Id = x.UserId,
                    Name = x.Username,
                    BadgeText = x.RoleName,
                    StatusClass = x.IsActive ? "active" : "inactive",
                    SubText1 = x.Email,
                    SubText2 = x.IsActive ? "Active" : "Inactive",
                    MetricText = x.IsLocked ? "Locked" : "Open",
                    BalanceText = x.FailedLoginCount.ToString(),
                    StatusLabel = ""
                }).ToList();
            }
            else if (SelectedEntity == "Beneficiary")
            {
                var res = ApiClient.GetAsync<List<BeneficiaryDto>>($"admin/beneficiaries?search={search}", token).GetAwaiter().GetResult();
                var list = res.Data ?? new List<BeneficiaryDto>();

                var filtered = list.AsQueryable();
                if (f1 == "Active") filtered = filtered.Where(x => x.IsActive);
                else if (f1 == "Inactive") filtered = filtered.Where(x => !x.IsActive);

                items = filtered.Select(x => (object)new
                {
                    Id = x.BeneficiaryId,
                    Name = x.Nickname,
                    BadgeText = x.BeneficiaryType,
                    StatusClass = x.IsActive ? "active" : "inactive",
                    SubText1 = x.TargetAccountNumber,
                    SubText2 = x.CreatorName,
                    MetricText = x.BankName,
                    BalanceText = "",
                    StatusLabel = ""
                }).ToList();
            }

            litRecordCount.Text = items.Count.ToString("N0");
            rptRecords.DataSource = items;
            rptRecords.DataBind();
            phEmptyList.Visible = items.Count == 0;

            // Maintain Selected Item state
            string selId = Session["AdminSelectedRecordId"]?.ToString();
            if (!string.IsNullOrEmpty(selId))
            {
                BindInspectorDetails(selId);
            }
        }

        protected void txtSearchKey_TextChanged(object sender, EventArgs e)
        {
            Session["AdminSelectedRecordId"] = null;
            LoadRecordsList();
            phNoSelection.Visible = true;
            phSelectionDetails.Visible = false;
        }

        protected void ddlFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            Session["AdminSelectedRecordId"] = null;
            LoadRecordsList();
            phNoSelection.Visible = true;
            phSelectionDetails.Visible = false;
        }

        protected void rptRecords_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectRecord")
            {
                string id = e.CommandArgument.ToString();
                Session["AdminSelectedRecordId"] = id;
                LoadRecordsList();
            }
        }

        private void BindInspectorDetails(string id)
        {
            phNoSelection.Visible = false;
            phSelectionDetails.Visible = true;

            // Reset Sub Inspectors
            phDetailsCustomer.Visible = false;
            phDetailsAccount.Visible = false;
            phDetailsCard.Visible = false;
            phDetailsLoan.Visible = false;
            phDetailsFD.Visible = false;
            phDetailsTransaction.Visible = false;
            phDetailsUser.Visible = false;
            phDetailsBeneficiary.Visible = false;

            // Reset all Action buttons
            btnActCustActivate.Visible = false;
            btnActCustDeactivate.Visible = false;
            btnActAccFreeze.Visible = false;
            btnActAccUnfreeze.Visible = false;
            btnActAccClose.Visible = false;
            btnActCardBlock.Visible = false;
            btnActCardUnblock.Visible = false;
            btnActCardReplace.Visible = false;
            btnActLoanClose.Visible = false;
            btnActFdClose.Visible = false;
            btnActUserUnlock.Visible = false;
            btnActBenDeactivate.Visible = false;
            btnActBenActivate.Visible = false;
            btnActBenRemove.Visible = false;

            string token = Session["Token"].ToString();

            if (SelectedEntity == "Customer")
            {
                phDetailsCustomer.Visible = true;

                var res = ApiClient.GetAsync<CustomerDto>($"customers/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litCustId.Text = data.CustomerId.ToString();
                    litCustName.Text = $"{data.FirstName} {data.LastName}";
                    litCustGender.Text = data.Gender ?? "N/A";
                    litCustDOB.Text = data.DOB.ToString("yyyy-MM-dd");
                    litCustEmail.Text = data.Email;
                    litCustPhone.Text = data.Phone;
                    litCustKYC.Text = data.KYCStatus;
                    litCustStatus.Text = data.IsActive ? "Active Profile" : "Deactivated Profile";

                    litMetaState.Text = data.IsActive ? "Active" : "Inactive";
                    litMetaTimestamp.Text = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC");

                    // Hide/Show contextual action buttons
                    if (data.IsActive) btnActCustDeactivate.Visible = true;
                    else btnActCustActivate.Visible = true;

                    // Address
                    var addrRes = ApiClient.GetAsync<List<AddressDto>>($"customers/{id}/addresses", token).GetAwaiter().GetResult();
                    var primaryAddr = addrRes.Data?.FirstOrDefault(x => x.IsPrimary) ?? addrRes.Data?.FirstOrDefault();
                    if (primaryAddr != null)
                    {
                        litCustAddress.Text = $"<div class='nested-item-card'><span>{primaryAddr.AddressLine1}, {primaryAddr.City}, {primaryAddr.State} {primaryAddr.PostalCode}, {primaryAddr.Country}</span></div>";
                    }
                    else
                    {
                        litCustAddress.Text = "<p style='font-size:0.8rem; color:var(--text-muted);'>No primary address registered.</p>";
                    }

                    // Accounts
                    var accRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{id}", token).GetAwaiter().GetResult();
                    var accounts = accRes.Data ?? new List<AccountDto>();
                    rptCustAccounts.DataSource = accounts;
                    rptCustAccounts.DataBind();
                    phCustNoAccounts.Visible = accounts.Count == 0;
                }
            }
            else if (SelectedEntity == "Account")
            {
                phDetailsAccount.Visible = true;

                var res = ApiClient.GetAsync<AccountDto>($"accounts/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litAccNo.Text = data.AccountNumber;
                    litAccType.Text = data.AccountType;
                    litAccBalance.Text = $"\u20B9{data.Balance:N2}";
                    litAccMin.Text = $"\u20B9{data.MinimumBalance:N2}";
                    litAccRate.Text = data.InterestRate.ToString("0.00");
                    litAccDate.Text = data.OpenedDate.ToString("yyyy-MM-dd HH:mm");
                    litAccOwnerName.Text = data.OwnerName;
                    litAccOwnerNo.Text = data.CustomerId.ToString();

                    litMetaState.Text = data.Status;
                    litMetaTimestamp.Text = data.OpenedDate.ToString("yyyy-MM-dd HH:mm");

                    // Actions
                    if (data.Status == "Active")
                    {
                        btnActAccFreeze.Visible = true;
                        btnActAccClose.Visible = true;
                    }
                    else if (data.Status == "Frozen")
                    {
                        btnActAccUnfreeze.Visible = true;
                        btnActAccClose.Visible = true;
                    }

                    // Cards
                    var cardRes = ApiClient.GetAsync<List<CardDto>>($"cards/account/{id}", token).GetAwaiter().GetResult();
                    var cards = cardRes.Data ?? new List<CardDto>();
                    rptAccCards.DataSource = cards;
                    rptAccCards.DataBind();
                    phAccNoCards.Visible = cards.Count == 0;

                    // Txns
                    var txRes = ApiClient.GetAsync<List<TransactionDto>>($"transactions/history?accountId={id}", token).GetAwaiter().GetResult();
                    var txns = txRes.Data ?? new List<TransactionDto>();
                    rptAccTxns.DataSource = txns.Take(5).ToList();
                    rptAccTxns.DataBind();
                    phAccNoTxns.Visible = txns.Count == 0;
                }
            }
            else if (SelectedEntity == "Card")
            {
                phDetailsCard.Visible = true;

                var res = ApiClient.GetAsync<CardDto>($"cards/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litCardNum.Text = data.CardNumberMasked;
                    litCardHolderName.Text = data.CardHolderName;
                    litCardExpiry.Text = data.ExpiryDate.ToString("MM/yy");
                    litCardLimitVal.Text = $"\u20B9{data.DailyLimit:N2}";
                    litCardStatusVal.Text = data.Status;
                    litCardIssued.Text = data.IssuedDate.ToString("yyyy-MM-dd HH:mm");
                    litCardAccNo.Text = data.AccountNumber;

                    // Fetch account category details
                    var accRes = ApiClient.GetAsync<AccountDto>($"accounts/{data.AccountId}", token).GetAwaiter().GetResult();
                    litCardAccType.Text = accRes.Data?.AccountType ?? "N/A";

                    litMetaState.Text = data.Status;
                    litMetaTimestamp.Text = data.IssuedDate.ToString("yyyy-MM-dd");

                    // Actions
                    if (data.Status == "Active")
                    {
                        btnActCardBlock.Visible = true;
                        btnActCardReplace.Visible = true;
                    }
                    else if (data.Status == "Blocked")
                    {
                        btnActCardUnblock.Visible = true;
                        btnActCardReplace.Visible = true;
                    }
                }
            }
            else if (SelectedEntity == "Loan")
            {
                phDetailsLoan.Visible = true;

                var res = ApiClient.GetAsync<LoanDto>($"loans/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litLoanIdVal.Text = data.LoanId.ToString();
                    litLoanAmtVal.Text = $"\u20B9{data.LoanAmount:N2}";
                    litLoanRemVal.Text = $"\u20B9{data.RemainingBalance:N2}";
                    litLoanRateVal.Text = data.InterestRate.ToString("0.00");
                    litLoanTenureVal.Text = data.TenureMonths.ToString();
                    litLoanDateVal.Text = data.AppliedDate.ToString("yyyy-MM-dd HH:mm");
                    litLoanBorrower.Text = data.BorrowerName;
                    litLoanBranchVal.Text = data.BranchName;

                    litMetaState.Text = data.Status;
                    litMetaTimestamp.Text = data.AppliedDate.ToString("yyyy-MM-dd");

                    if (data.Status == "Active" && data.RemainingBalance > 0)
                    {
                        btnActLoanClose.Visible = true;
                    }

                    // Repayments Schedule
                    var schedRes = ApiClient.GetAsync<List<JObject>>($"loans/{id}/schedule", token).GetAwaiter().GetResult();
                    var schedule = schedRes.Data ?? new List<JObject>();
                    rptLoanSchedule.DataSource = schedule;
                    rptLoanSchedule.DataBind();
                    phLoanNoSchedule.Visible = schedule.Count == 0;
                }
            }
            else if (SelectedEntity == "FD")
            {
                phDetailsFD.Visible = true;

                var res = ApiClient.GetAsync<FDDto>($"fds/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litFdIdVal.Text = data.FDId.ToString();
                    litFdPrincipal.Text = $"\u20B9{data.PrincipalAmount:N2}";
                    litFdRate.Text = data.InterestRate.ToString("0.00");
                    litFdTenure.Text = data.TenureMonths.ToString();
                    litFdMatAmt.Text = $"\u20B9{data.MaturityAmount:N2}";
                    litFdMatDate.Text = data.MaturityDate.ToString("yyyy-MM-dd");
                    litFdOwner.Text = data.CustomerName;
                    litFdFundingAcc.Text = data.FundingAccountNumber;

                    litMetaState.Text = data.Status;
                    litMetaTimestamp.Text = data.CreatedAt.ToString("yyyy-MM-dd");

                    if (data.Status == "Active")
                    {
                        btnActFdClose.Visible = true;
                    }
                }
            }
            else if (SelectedEntity == "Transaction")
            {
                phDetailsTransaction.Visible = true;

                var res = ApiClient.GetAsync<TransactionDto>($"transactions/{id}", token).GetAwaiter().GetResult();
                if (res.Success && res.Data != null)
                {
                    var data = res.Data;
                    litTxNum.Text = data.TransactionNumber;
                    litTxAmt.Text = $"\u20B9{data.Amount:N2}";
                    litTxType.Text = data.TransactionType;
                    litTxStatus.Text = data.Status;
                    litTxDate.Text = data.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
                    litTxRemarks.Text = string.IsNullOrEmpty(data.Remarks) ? "N/A" : data.Remarks;
                    litTxFrom.Text = string.IsNullOrEmpty(data.FromAccountNumber) ? "External / Deposit Counter" : data.FromAccountNumber;
                    litTxTo.Text = string.IsNullOrEmpty(data.ToAccountNumber) ? "External / Withdrawal Counter" : data.ToAccountNumber;

                    litMetaState.Text = data.Status;
                    litMetaTimestamp.Text = data.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                }
            }
            else if (SelectedEntity == "User")
            {
                phDetailsUser.Visible = true;

                // Load from Repeater context
                string tokenVal = Session["Token"].ToString();
                var res = ApiClient.GetAsync<List<UserDto>>($"admin/users", tokenVal).GetAwaiter().GetResult();
                var userObj = res.Data?.FirstOrDefault(x => x.UserId.ToString() == id);
                if (userObj != null)
                {
                    litUserId.Text = userObj.UserId.ToString();
                    litUserUsername.Text = userObj.Username;
                    litUserEmail.Text = userObj.Email;
                    litUserRole.Text = userObj.RoleName;
                    litUserDate.Text = userObj.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                    litUserLocked.Text = userObj.IsLocked ? "Locked out (Security)" : "Open (Active)";
                    litUserFails.Text = userObj.FailedLoginCount.ToString();

                    litMetaState.Text = userObj.IsActive ? "Active" : "Inactive";
                    litMetaTimestamp.Text = userObj.CreatedAt.ToString("yyyy-MM-dd");

                    if (userObj.IsLocked || userObj.FailedLoginCount > 0)
                    {
                        btnActUserUnlock.Visible = true;
                    }
                }
            }
            else if (SelectedEntity == "Beneficiary")
            {
                phDetailsBeneficiary.Visible = true;

                string tokenVal = Session["Token"].ToString();
                var res = ApiClient.GetAsync<List<BeneficiaryDto>>($"admin/beneficiaries", tokenVal).GetAwaiter().GetResult();
                var benObj = res.Data?.FirstOrDefault(x => x.BeneficiaryId.ToString() == id);
                if (benObj != null)
                {
                    litBenId.Text = benObj.BeneficiaryId.ToString();
                    litBenNickname.Text = string.IsNullOrEmpty(benObj.Nickname) ? "N/A" : benObj.Nickname;
                    litBenType.Text = benObj.BeneficiaryType;
                    litBenStatus.Text = benObj.IsActive ? "Active Link" : "Disabled Link";
                    litBenTargetAcc.Text = benObj.TargetAccountNumber;
                    litBenBank.Text = string.IsNullOrEmpty(benObj.BankName) ? "Internal Transfer Account" : benObj.BankName;
                    litBenIFSC.Text = string.IsNullOrEmpty(benObj.IFSCCode) ? "N/A" : benObj.IFSCCode;
                    litBenDate.Text = benObj.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                    litBenCreator.Text = benObj.CreatorName;

                    litMetaState.Text = benObj.IsActive ? "Active" : "Inactive";
                    litMetaTimestamp.Text = benObj.CreatedAt.ToString("yyyy-MM-dd");

                    if (benObj.IsActive) btnActBenDeactivate.Visible = true;
                    else btnActBenActivate.Visible = true;

                    btnActBenRemove.Visible = true;
                }
            }
        }

        protected void Action_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            var btn = (LinkButton)sender;
            string command = btn.CommandName;
            string selId = Session["AdminSelectedRecordId"]?.ToString();
            if (string.IsNullOrEmpty(selId)) return;

            string token = Session["Token"].ToString();
            bool isSuccess = false;
            string msg = "";

            if (command == "ActivateCustomer")
            {
                var response = ApiClient.PutAsync<object, object>($"customers/{selId}/status", new { IsActive = true }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Customer status set to ACTIVE.";
            }
            else if (command == "DeactivateCustomer")
            {
                var response = ApiClient.PutAsync<object, object>($"customers/{selId}/status", new { IsActive = false }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Customer status set to DEACTIVATED.";
            }
            else if (command == "FreezeAccount")
            {
                var response = ApiClient.PutAsync<object, object>($"accounts/{selId}/status", new { Status = "Frozen" }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Account frozen successfully.";
            }
            else if (command == "UnfreezeAccount")
            {
                var response = ApiClient.PutAsync<object, object>($"accounts/{selId}/status", new { Status = "Active" }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Account unfrozen successfully.";
            }
            else if (command == "CloseAccount")
            {
                var response = ApiClient.PutAsync<object, object>($"accounts/{selId}/status", new { Status = "Closed" }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Account closed successfully.";
            }
            else if (command == "BlockCard")
            {
                var response = ApiClient.PutAsync<object, object>($"cards/{selId}/status", new { Status = "Blocked", BlockedBy = "Admin" }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Card blocked successfully.";
            }
            else if (command == "UnblockCard")
            {
                var response = ApiClient.PutAsync<object, object>($"cards/{selId}/status", new { Status = "Active", BlockedBy = (string)null }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Card unblocked and activated.";
            }
            else if (command == "ReplaceCard")
            {
                // Trigger replacement queue approve
                var response = ApiClient.PostAsync<object, object>($"admin/requests/REPLACE_{selId}/approve", new { }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Card replacement dispatched and new card issued.";
            }
            else if (command == "CloseLoan")
            {
                var response = ApiClient.PostAsync<object, object>($"admin/loans/{selId}/close", new { }, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "Loan settled and closed.";
            }
            else if (command == "CloseFD")
            {
                var response = ApiClient.PostAsync<object, object>($"fds/{selId}/close", null, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "FD early closed and payouts credited.";
            }
            else if (command == "UnlockUser")
            {
                var response = ApiClient.PostAsync<object, object>($"auth/users/{selId}/unlock", null, token).GetAwaiter().GetResult();
                isSuccess = response.Success; msg = response.Message ?? "User credentials unlocked successfully.";
            }
            else if (command == "DeactivateBeneficiary" || command == "ActivateBeneficiary")
            {
                // Find creator customer ID
                var listRes = ApiClient.GetAsync<List<BeneficiaryDto>>($"admin/beneficiaries", token).GetAwaiter().GetResult();
                var benObj = listRes.Data?.FirstOrDefault(x => x.BeneficiaryId.ToString() == selId);
                if (benObj != null)
                {
                    bool setStatus = (command == "ActivateBeneficiary");
                    var response = ApiClient.PutAsync<object, object>($"beneficiaries/{selId}/status", new { CustomerId = benObj.CustomerId, IsActive = setStatus }, token).GetAwaiter().GetResult();
                    isSuccess = response.Success; msg = response.Message ?? $"Beneficiary active state updated to: {setStatus}.";
                }
            }
            else if (command == "RemoveBeneficiary")
            {
                var listRes = ApiClient.GetAsync<List<BeneficiaryDto>>($"admin/beneficiaries", token).GetAwaiter().GetResult();
                var benObj = listRes.Data?.FirstOrDefault(x => x.BeneficiaryId.ToString() == selId);
                if (benObj != null)
                {
                    var response = ApiClient.DeleteAsync<object>($"beneficiaries/{selId}?customerId={benObj.CustomerId}", token).GetAwaiter().GetResult();
                    isSuccess = response.Success; msg = response.Message ?? "Beneficiary successfully removed.";
                }
            }

            if (isSuccess)
            {
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = msg;
                LoadEntitySummary();
                LoadRecordsList();
                if (command == "RemoveBeneficiary")
                {
                    Session["AdminSelectedRecordId"] = null;
                    phNoSelection.Visible = true;
                    phSelectionDetails.Visible = false;
                }
                else
                {
                    BindInspectorDetails(selId);
                }
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = msg;
            }
        }
    }

    // DTO Classes
    public class CustomerDto
    {
        public int CustomerId { get; set; }
        public string CustomerNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Gender { get; set; }
        public DateTime DOB { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string CustomerType { get; set; }
        public string KYCStatus { get; set; }
        public bool IsActive { get; set; }
    }

    public class AddressDto
    {
        public int AddressId { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class NomineeDto
    {
        public int NomineeId { get; set; }
        public string NomineeName { get; set; }
        public string Relationship { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class AccountDto
    {
        public int AccountId { get; set; }
        public string AccountNumber { get; set; }
        public int CustomerId { get; set; }
        public string OwnerName { get; set; }
        public string AccountType { get; set; }
        public decimal Balance { get; set; }
        public decimal MinimumBalance { get; set; }
        public decimal InterestRate { get; set; }
        public string Status { get; set; }
        public DateTime OpenedDate { get; set; }
    }

    public class CardDto
    {
        public int CardId { get; set; }
        public int AccountId { get; set; }
        public string CardNumberMasked { get; set; }
        public string CardHolderName { get; set; }
        public DateTime ExpiryDate { get; set; }
        public decimal DailyLimit { get; set; }
        public string Status { get; set; }
        public DateTime IssuedDate { get; set; }
        public string AccountNumber { get; set; }
        public int CustomerId { get; set; }
    }

    public class LoanDto
    {
        public int LoanId { get; set; }
        public string BorrowerName { get; set; }
        public decimal LoanAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal RemainingBalance { get; set; }
        public string Status { get; set; }
        public DateTime AppliedDate { get; set; }
        public string BranchName { get; set; }
        public int CustomerId { get; set; }
    }

    public class FDDto
    {
        public int FDId { get; set; }
        public string CustomerName { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public decimal MaturityAmount { get; set; }
        public DateTime MaturityDate { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string FundingAccountNumber { get; set; }
        public int CustomerId { get; set; }
    }

    public class TransactionDto
    {
        public long TransactionId { get; set; }
        public string TransactionNumber { get; set; }
        public string TransactionType { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
        public DateTime CreatedAt { get; set; }
        public string FromAccountNumber { get; set; }
        public string ToAccountNumber { get; set; }
    }

    public class UserDto
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public bool IsLocked { get; set; }
        public int FailedLoginCount { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public string RoleName { get; set; }
        public int? CustomerId { get; set; }
    }

    public class BeneficiaryDto
    {
        public int BeneficiaryId { get; set; }
        public string CreatorName { get; set; }
        public string Nickname { get; set; }
        public string BeneficiaryType { get; set; }
        public string BankName { get; set; }
        public string IFSCCode { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public string TargetAccountNumber { get; set; }
        public int CustomerId { get; set; }
    }
}