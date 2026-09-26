using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Customer
{
    public partial class Beneficiaries : System.Web.UI.Page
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
                LoadBeneficiariesList();
            }
        }

        private void LoadBeneficiariesList()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            string selectedIdStr = Session["SelectedBeneficiaryId"]?.ToString();

            var response = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();

            int total = 0;
            int active = 0;
            int inactive = 0;
            int internalBens = 0;
            string primaryBen = "None";
            string lastAdded = "N/A";

            var list = new List<BeneficiaryDisplayItem>();

            if (response.Success && response.Data != null)
            {
                total = response.Data.Count;
                var activeList = response.Data.Where(b => b.IsActive).ToList();
                active = activeList.Count;
                inactive = total - active;
                internalBens = response.Data.Count(b => b.BeneficiaryType == "Internal");

                var latestBen = response.Data.OrderByDescending(b => b.BeneficiaryId).FirstOrDefault();
                if (latestBen != null)
                {
                    primaryBen = string.IsNullOrEmpty(latestBen.Nickname) ? latestBen.BeneficiaryName : latestBen.Nickname;
                    if (latestBen.CreatedAt.HasValue)
                    {
                        DateTime dt = latestBen.CreatedAt.Value.ToLocalTime();
                        lastAdded = (dt.Date == DateTime.Today) ? "Today" : dt.ToString("dd MMM yyyy");
                    }
                    else
                    {
                        lastAdded = "Recent";
                    }
                }

                // Format list items
                foreach (var b in response.Data)
                {
                    bool isSelected = (b.BeneficiaryId.ToString() == selectedIdStr);
                    list.Add(new BeneficiaryDisplayItem
                    {
                        BeneficiaryId = b.BeneficiaryId,
                        Nickname = string.IsNullOrEmpty(b.Nickname) ? "Direct Payee" : b.Nickname,
                        BeneficiaryName = b.BeneficiaryName,
                        AccountNumber = b.AccountNumber,
                        BankName = string.IsNullOrEmpty(b.BankName) ? "Apex Trust" : b.BankName,
                        IsActive = b.IsActive,
                        IsSelected = isSelected
                    });
                }
            }

            // Fallback default selection
            if (string.IsNullOrEmpty(selectedIdStr) && list.Count > 0)
            {
                selectedIdStr = list[0].BeneficiaryId.ToString();
                Session["SelectedBeneficiaryId"] = selectedIdStr;
                list[0].IsSelected = true;
            }

            // Set Header Counts
            litTotalCountHeader.Text = $"{total} Beneficiaries";
            litActiveCountHeader.Text = $"{active} Active";
            litInactiveCountHeader.Text = $"{inactive} Inactive";

            // Set Summary Bar values
            litRegisteredCount.Text = total.ToString();
            litInternalCount.Text = internalBens.ToString();
            litPrimaryName.Text = primaryBen;
            litLastAddedDate.Text = lastAdded;

            // Bind selector Repeater
            rptBeneficiaries.DataSource = list;
            rptBeneficiaries.DataBind();

            phEmptyState.Visible = (total == 0);
            rptBeneficiaries.Visible = (total > 0);

            // Bind Details Workspace
            if (response.Success && response.Data != null && !string.IsNullOrEmpty(selectedIdStr))
            {
                var selected = response.Data.FirstOrDefault(b => b.BeneficiaryId.ToString() == selectedIdStr);
                if (selected != null)
                {
                    phSelectedBeneficiary.Visible = true;
                    litSelName.Text = selected.BeneficiaryName;
                    litSelNickname.Text = string.IsNullOrEmpty(selected.Nickname) ? "Direct Payee" : selected.Nickname;

                    // Mask Account Number
                    string rawAcc = selected.AccountNumber;
                    string masked = rawAcc.Length > 4
                        ? rawAcc.Substring(0, 3) + "xxxx" + rawAcc.Substring(rawAcc.Length - 4)
                        : "xxxx";
                    litSelAccount.Text = masked;
                    btnRevealAccount.Attributes["data-masked"] = masked;
                    btnRevealAccount.Attributes["data-unmasked"] = rawAcc;

                    litSelType.Text = selected.BeneficiaryType;
                    litSelBank.Text = string.IsNullOrEmpty(selected.BankName) ? "Apex Trust" : selected.BankName;
                    
                    if (selected.CreatedAt.HasValue)
                    {
                        DateTime sdt = selected.CreatedAt.Value.ToLocalTime();
                        litSelAdded.Text = (sdt.Date == DateTime.Today) ? "Today" : sdt.ToString("dd MMM yyyy");
                    }
                    else
                    {
                        litSelAdded.Text = "Recent";
                    }
                    litSelStatus.Text = selected.IsActive ? "Active" : "Inactive";
                    litSelUpdated.Text = "Today";

                    txtRenameNickname.Text = selected.Nickname ?? "";
                    btnToggleStatus.Text = selected.IsActive ? "Deactivate" : "Activate";

                    // Disable Transfer button when recipient is deactivated
                    if (!selected.IsActive)
                    {
                        btnTransfer.Enabled = false;
                        btnTransfer.CssClass = "btn-auth-submit btn-disabled";
                        btnTransfer.Style["opacity"] = "0.45";
                        btnTransfer.Style["pointer-events"] = "none";
                        btnTransfer.Style["cursor"] = "not-allowed";
                        btnTransfer.Style["filter"] = "grayscale(1)";
                    }
                    else
                    {
                        btnTransfer.Enabled = true;
                        btnTransfer.CssClass = "btn-auth-submit";
                        btnTransfer.Style.Remove("opacity");
                        btnTransfer.Style.Remove("pointer-events");
                        btnTransfer.Style.Remove("cursor");
                        btnTransfer.Style.Remove("filter");
                    }
                }
                else
                {
                    phSelectedBeneficiary.Visible = false;
                }
            }
            else
            {
                phSelectedBeneficiary.Visible = false;
            }
        }

        protected void rptBeneficiaries_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "ViewDetails")
            {
                Session["SelectedBeneficiaryId"] = e.CommandArgument.ToString();
                LoadBeneficiariesList();
            }
        }


        private void ClearModalErrors()
        {
            if (lblIfscError != null) { lblIfscError.Visible = false; lblIfscError.Text = ""; }
            if (lblAccountNumberError != null) { lblAccountNumberError.Visible = false; lblAccountNumberError.Text = ""; }
            if (lblConfirmAccountNumberError != null) { lblConfirmAccountNumberError.Visible = false; lblConfirmAccountNumberError.Text = ""; }
            if (lblNicknameError != null) { lblNicknameError.Visible = false; lblNicknameError.Text = ""; }
            if (lblFullNameError != null) { lblFullNameError.Visible = false; lblFullNameError.Text = ""; }
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
        }

        protected void txtAddIFSC_TextChanged(object sender, EventArgs e)
        {
            ClearModalErrors();

            string ifsc = txtAddIFSC.Text.Trim();
            if (string.IsNullOrEmpty(ifsc))
            {
                pnlBranchDetailsDisplay.Visible = false;
                lblIfscError.Text = "IFSC code is required.";
                lblIfscError.Visible = true;
                return;
            }

            string token = Session["Token"].ToString();
            var response = ApiClient.GetAsync<BranchDetailsDto>($"branches/ifsc/{ifsc}", token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                pnlBranchDetailsDisplay.Visible = true;
                litBranchNameDisplay.Text = response.Data.BranchName;
                litBranchCityDisplay.Text = response.Data.City;
            }
            else
            {
                pnlBranchDetailsDisplay.Visible = false;
                lblIfscError.Text = "Invalid IFSC Code. No matching branch found.";
                lblIfscError.Visible = true;
            }
        }

        protected void btnOpenAddModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            ClearModalErrors();
            txtAddAccountNumber.Text = "";
            txtAddConfirmAccountNumber.Text = "";
            txtAddNickname.Text = "";
            txtAddFullName.Text = "";
            txtAddIFSC.Text = "";
            pnlBranchDetailsDisplay.Visible = false;
            pnlVerifyPreview.Visible = false;
            btnConfirmAdd.Visible = false;
            btnVerifyAccount.Visible = true;
            ViewState["VerifiedAccountNumber"] = null;

            pnlAddBeneficiaryModal.Visible = true;
            updAddBeneficiaryModal.Update();
        }

        protected void btnCloseAddModal_Click(object sender, EventArgs e)
        {
            pnlAddBeneficiaryModal.Visible = false;
            updAddBeneficiaryModal.Update();
        }

        protected void btnVerifyAccount_Click(object sender, EventArgs e)
        {
            ClearModalErrors();

            string ifsc = txtAddIFSC.Text.Trim();
            string accNum = txtAddAccountNumber.Text.Trim();
            string confirmAccNum = txtAddConfirmAccountNumber.Text.Trim();
            string nickname = txtAddNickname.Text.Trim();
            string fullName = txtAddFullName.Text.Trim();

            bool hasError = false;

            if (string.IsNullOrEmpty(ifsc))
            {
                lblIfscError.Text = "IFSC code is required.";
                lblIfscError.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(accNum))
            {
                lblAccountNumberError.Text = "Account number is required.";
                lblAccountNumberError.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(confirmAccNum))
            {
                lblConfirmAccountNumberError.Text = "Confirm account number is required.";
                lblConfirmAccountNumberError.Visible = true;
                hasError = true;
            }
            else if (accNum != confirmAccNum)
            {
                lblConfirmAccountNumberError.Text = "Account numbers do not match.";
                lblConfirmAccountNumberError.Visible = true;
                hasError = true;
            }

            if (string.IsNullOrEmpty(fullName))
            {
                lblFullNameError.Text = "Payee full name is required.";
                lblFullNameError.Visible = true;
                hasError = true;
            }

            if (hasError)
            {
                pnlVerifyPreview.Visible = false;
                btnConfirmAdd.Visible = false;
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 1. Verify IFSC Code and branch
            var branchRes = ApiClient.GetAsync<BranchDetailsDto>($"branches/ifsc/{ifsc}", token).GetAwaiter().GetResult();
            if (!branchRes.Success || branchRes.Data == null)
            {
                pnlBranchDetailsDisplay.Visible = false;
                lblIfscError.Text = "Invalid IFSC Code. No matching branch found.";
                lblIfscError.Visible = true;
                pnlVerifyPreview.Visible = false;
                btnConfirmAdd.Visible = false;
                return;
            }
            pnlBranchDetailsDisplay.Visible = true;
            litBranchNameDisplay.Text = branchRes.Data.BranchName;
            litBranchCityDisplay.Text = branchRes.Data.City;

            // 2. Safeguard rule: Own account cannot be added as beneficiary
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accountsRes.Success && accountsRes.Data != null)
            {
                if (accountsRes.Data.Any(a => a.AccountNumber == accNum))
                {
                    lblAccountNumberError.Text = "Validation violation: You cannot register your own account as a beneficiary.";
                    lblAccountNumberError.Visible = true;
                    pnlVerifyPreview.Visible = false;
                    btnConfirmAdd.Visible = false;
                    return;
                }
            }

            // 3. Duplicate check: Cannot add already registered beneficiary
            var benResponse = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();
            if (benResponse.Success && benResponse.Data != null)
            {
                if (benResponse.Data.Any(b => b.AccountNumber == accNum))
                {
                    lblAccountNumberError.Text = "This beneficiary has already been added to your profile.";
                    lblAccountNumberError.Visible = true;
                    pnlVerifyPreview.Visible = false;
                    btnConfirmAdd.Visible = false;
                    return;
                }
            }

            // 4. Verify target account existence and active status
            var searchResponse = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={accNum}", token).GetAwaiter().GetResult();
            if (searchResponse.Success && searchResponse.Data != null)
            {
                var acc = searchResponse.Data;
                pnlVerifyPreview.Visible = true;
                litPreviewHolder.Text = acc.CustomerName;
                litPreviewType.Text = acc.AccountType;
                litPreviewStatus.Text = acc.Status;

                if (acc.Status == "Active")
                {
                    btnConfirmAdd.Visible = true;
                    btnVerifyAccount.Visible = false;
                    ViewState["VerifiedAccountNumber"] = accNum;
                }
                else
                {
                    lblAccountNumberError.Text = $"Target account is '{acc.Status}'. Only active accounts can be registered.";
                    lblAccountNumberError.Visible = true;
                    btnConfirmAdd.Visible = false;
                }
            }
            else
            {
                lblAccountNumberError.Text = "Account not found. Please review the account number.";
                lblAccountNumberError.Visible = true;
                pnlVerifyPreview.Visible = false;
                btnConfirmAdd.Visible = false;
            }
        }

        protected void btnConfirmAdd_Click(object sender, EventArgs e)
        {
            ClearModalErrors();

            string accNum = txtAddAccountNumber.Text.Trim();
            string confirmAccNum = txtAddConfirmAccountNumber.Text.Trim();
            string nickname = txtAddNickname.Text.Trim();
            string ifsc = txtAddIFSC.Text.Trim();
            string fullName = txtAddFullName.Text.Trim();
            string bankName = "Apex Trust";

            // 1. Check if user is trying to submit without verification session
            string verifiedStateAccNum = ViewState["VerifiedAccountNumber"]?.ToString();
            if (string.IsNullOrEmpty(verifiedStateAccNum))
            {
                lblAccountNumberError.Text = "Please verify the target account number first.";
                lblAccountNumberError.Visible = true;
                ResetVerificationState();
                return;
            }

            // 2. Mismatch/Tamper check: if they changed the account number after verifying
            if (verifiedStateAccNum != accNum)
            {
                lblAccountNumberError.Text = "Account number was modified after verification. Please verify again.";
                lblAccountNumberError.Visible = true;
                ResetVerificationState();
                return;
            }

            // 3. Check matching account numbers
            if (accNum != confirmAccNum)
            {
                lblConfirmAccountNumberError.Text = "Account numbers do not match.";
                lblConfirmAccountNumberError.Visible = true;
                ResetVerificationState();
                return;
            }

            // 4. Validate fields are not empty
            if (string.IsNullOrEmpty(ifsc))
            {
                lblIfscError.Text = "IFSC code is required.";
                lblIfscError.Visible = true;
                ResetVerificationState();
                return;
            }

            if (string.IsNullOrEmpty(fullName))
            {
                lblFullNameError.Text = "Payee full name is required.";
                lblFullNameError.Visible = true;
                ResetVerificationState();
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 5. Check real existence of the IFSC Code
            var branchRes = ApiClient.GetAsync<BranchDetailsDto>($"branches/ifsc/{ifsc}", token).GetAwaiter().GetResult();
            if (!branchRes.Success || branchRes.Data == null)
            {
                lblIfscError.Text = "Invalid IFSC Code. No matching branch found.";
                lblIfscError.Visible = true;
                ResetVerificationState();
                return;
            }

            // 6. Own account safeguard check
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accountsRes.Success && accountsRes.Data != null)
            {
                if (accountsRes.Data.Any(a => a.AccountNumber == accNum))
                {
                    lblAccountNumberError.Text = "Validation violation: You cannot register your own account as a beneficiary.";
                    lblAccountNumberError.Visible = true;
                    ResetVerificationState();
                    return;
                }
            }

            // 7. Duplicate check
            var benResponse = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();
            if (benResponse.Success && benResponse.Data != null)
            {
                if (benResponse.Data.Any(b => b.AccountNumber == accNum))
                {
                    lblAccountNumberError.Text = "This beneficiary has already been added to your profile.";
                    lblAccountNumberError.Visible = true;
                    ResetVerificationState();
                    return;
                }
            }

            // 8. Check real existence and status of the account number
            var searchResponse = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={accNum}", token).GetAwaiter().GetResult();
            if (!searchResponse.Success || searchResponse.Data == null)
            {
                lblAccountNumberError.Text = "Account not found. Please review the account number.";
                lblAccountNumberError.Visible = true;
                ResetVerificationState();
                return;
            }

            var acc = searchResponse.Data;
            if (acc.Status != "Active")
            {
                lblAccountNumberError.Text = $"Target account status is '{acc.Status}'. Only active accounts can be registered.";
                lblAccountNumberError.Visible = true;
                ResetVerificationState();
                return;
            }

            // 9. If everything passes, construct the payload and submit!
            var payload = new
            {
                CustomerId = customerId,
                BeneficiaryAccountNumber = accNum,
                Nickname = string.IsNullOrEmpty(nickname) ? null : nickname,
                BeneficiaryType = "Internal",
                BankName = bankName,
                IFSCCode = ifsc
            };

            var response = ApiClient.PostAsync<object, object>("beneficiaries", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Beneficiary registered successfully!");
                txtAddAccountNumber.Text = "";
                txtAddConfirmAccountNumber.Text = "";
                txtAddNickname.Text = "";
                txtAddFullName.Text = "";
                txtAddIFSC.Text = "";
                pnlBranchDetailsDisplay.Visible = false;
                pnlVerifyPreview.Visible = false;
                btnConfirmAdd.Visible = false;
                btnVerifyAccount.Visible = true;
                ViewState["VerifiedAccountNumber"] = null;
                pnlAddBeneficiaryModal.Visible = false;
                updAddBeneficiaryModal.Update();
                LoadBeneficiariesList();
            }
            else
            {
                lblAccountNumberError.Text = response.Message ?? "Failed to register beneficiary.";
                lblAccountNumberError.Visible = true;
            }
        }

        private void ResetVerificationState()
        {
            btnConfirmAdd.Visible = false;
            btnVerifyAccount.Visible = true;
            pnlVerifyPreview.Visible = false;
            ViewState["VerifiedAccountNumber"] = null;
        }

        protected void btnRename_Click(object sender, EventArgs e)
        {
            Page.Validate("RenameGroup");
            if (!Page.IsValid) return;

            string selectedIdStr = Session["SelectedBeneficiaryId"]?.ToString();
            if (string.IsNullOrEmpty(selectedIdStr)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int beneficiaryId = Convert.ToInt32(selectedIdStr);

            var payload = new
            {
                CustomerId = customerId,
                Nickname = txtRenameNickname.Text.Trim()
            };

            var response = ApiClient.PutAsync<object, object>($"beneficiaries/{beneficiaryId}/nickname", payload, token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Nickname updated successfully!");
                LoadBeneficiariesList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to update nickname.");
            }
        }

        protected void btnToggleStatus_Click(object sender, EventArgs e)
        {
            string selectedIdStr = Session["SelectedBeneficiaryId"]?.ToString();
            if (string.IsNullOrEmpty(selectedIdStr)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int beneficiaryId = Convert.ToInt32(selectedIdStr);

            // Fetch current beneficiary data to check active status
            var response = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                var selected = response.Data.FirstOrDefault(b => b.BeneficiaryId == beneficiaryId);
                if (selected != null)
                {
                    bool newActive = !selected.IsActive;
                    var payload = new
                    {
                        CustomerId = customerId,
                        IsActive = newActive
                    };

                    var statusResponse = ApiClient.PutAsync<object, object>($"beneficiaries/{beneficiaryId}/status", payload, token).GetAwaiter().GetResult();
                    if (statusResponse.Success)
                    {
                        ShowSuccessMessage($"Beneficiary successfully {(newActive ? "activated" : "deactivated")}.");
                        LoadBeneficiariesList();
                    }
                    else
                    {
                        ShowErrorMessage(statusResponse.Message ?? "Failed to toggle status.");
                    }
                }
            }
        }

        protected void btnRemove_Click(object sender, EventArgs e)
        {
            string selectedIdStr = Session["SelectedBeneficiaryId"]?.ToString();
            if (string.IsNullOrEmpty(selectedIdStr)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int beneficiaryId = Convert.ToInt32(selectedIdStr);

            var response = ApiClient.DeleteAsync<object>($"beneficiaries/{beneficiaryId}?customerId={customerId}", token).GetAwaiter().GetResult();
            if (response.Success)
            {
                ShowSuccessMessage("Beneficiary removed successfully.");
                Session["SelectedBeneficiaryId"] = null;
                LoadBeneficiariesList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to remove beneficiary.");
            }
        }

        protected void btnTransfer_Click(object sender, EventArgs e)
        {
            string selectedIdStr = Session["SelectedBeneficiaryId"]?.ToString();
            if (string.IsNullOrEmpty(selectedIdStr)) return;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();
            int beneficiaryId = Convert.ToInt32(selectedIdStr);

            var response = ApiClient.GetAsync<List<BeneficiaryDisplayDto>>($"beneficiaries/customer/{customerId}", token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                var selected = response.Data.FirstOrDefault(b => b.BeneficiaryId == beneficiaryId);
                if (selected != null)
                {
                    if (!selected.IsActive)
                    {
                        ShowErrorMessage("Transfers to deactivated recipients are restricted. Please activate the recipient first.");
                        return;
                    }

                    // Preselect beneficiary on Transfer page by passing account details
                    Session["ActiveAccountId"] = Session["ActiveAccountId"];

                    // Format compound selection value exactly as it is bound in Transfer.aspx dropdown:
                    // AccountNumber|BeneficiaryName|Nickname|BankName|IFSCCode|Status
                    string compValue = $"{selected.AccountNumber}|{selected.BeneficiaryName}|{selected.Nickname ?? "No Nickname"}|{selected.BankName ?? "Apex Trust"}|{selected.IFSCCode ?? "N/A"}|{(selected.IsActive ? "Verified" : "Pending")}";
                    Session["PreselectedBeneficiaryValue"] = compValue;

                    Response.Redirect("~/Pages/Customer/Transfer.aspx");
                }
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

    public class BeneficiaryDisplayItem
    {
        public int BeneficiaryId { get; set; }
        public string Nickname { get; set; }
        public string BeneficiaryName { get; set; }
        public string AccountNumber { get; set; }
        public string BankName { get; set; }
        public bool IsActive { get; set; }
        public bool IsSelected { get; set; }
    }

    public class BranchDetailsDto
    {
        public string BranchName { get; set; }
        public string City { get; set; }
        public string State { get; set; }
    }
}