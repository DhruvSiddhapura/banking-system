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

                if (activeList.Count > 0)
                {
                    primaryBen = string.IsNullOrEmpty(activeList[0].Nickname) ? activeList[0].BeneficiaryName : activeList[0].Nickname;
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

                    litSelType.Text = selected.BeneficiaryType;
                    litSelBank.Text = string.IsNullOrEmpty(selected.BankName) ? "Apex Trust" : selected.BankName;
                    litSelAdded.Text = "Recent";
                    litSelStatus.Text = selected.IsActive ? "Active" : "Inactive";
                    litSelUpdated.Text = "Today";

                    txtRenameNickname.Text = selected.Nickname ?? "";
                    btnToggleStatus.Text = selected.IsActive ? "Deactivate" : "Activate";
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

        protected void btnOpenAddModal_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlAddBeneficiaryModal.Visible = true;

            // Clear inputs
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
        }

        protected void btnCancelAddModal_Click(object sender, EventArgs e)
        {
            pnlAddBeneficiaryModal.Visible = false;
        }

        protected void txtAddIFSC_TextChanged(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string ifsc = txtAddIFSC.Text.Trim();
            if (string.IsNullOrEmpty(ifsc))
            {
                pnlBranchDetailsDisplay.Visible = false;
                return;
            }

            string token = Session["Token"].ToString();
            var response = ApiClient.GetAsync<BranchDetailsDto>($"branches/ifsc/{ifsc}", token).GetAwaiter().GetResult();
            if (response.Success && response.Data != null)
            {
                pnlBranchDetailsDisplay.Visible = true;
                litBranchNameDisplay.Text = response.Data.BranchName;
                litBranchCityDisplay.Text = response.Data.City;
                ShowSuccessMessage("IFSC Code verified successfully!");
            }
            else
            {
                pnlBranchDetailsDisplay.Visible = false;
                ShowErrorMessage("Invalid IFSC Code. No matching branch found.");
            }
        }

        protected void btnVerifyAccount_Click(object sender, EventArgs e)
        {
            Page.Validate("AddBeneficiaryGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string ifsc = txtAddIFSC.Text.Trim();
            string accNum = txtAddAccountNumber.Text.Trim();
            string confirmAccNum = txtAddConfirmAccountNumber.Text.Trim();
            string nickname = txtAddNickname.Text.Trim();
            string fullName = txtAddFullName.Text.Trim();

            if (string.IsNullOrEmpty(ifsc))
            {
                ShowErrorMessage("Please enter the IFSC code.");
                return;
            }

            if (!pnlBranchDetailsDisplay.Visible)
            {
                ShowErrorMessage("Please enter a valid IFSC code and verify the branch first.");
                return;
            }

            if (string.IsNullOrEmpty(accNum))
            {
                ShowErrorMessage("Please enter an account number to verify.");
                return;
            }

            if (accNum != confirmAccNum)
            {
                ShowErrorMessage("Account number and confirm account number do not match.");
                return;
            }

            if (string.IsNullOrEmpty(fullName))
            {
                ShowErrorMessage("Please enter the full name of the payee.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // Safeguard rule: Own account cannot be added as beneficiary
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accountsRes.Success && accountsRes.Data != null)
            {
                if (accountsRes.Data.Any(a => a.AccountNumber == accNum))
                {
                    ShowErrorMessage("Validation violation: You cannot register your own account as a beneficiary.");
                    pnlVerifyPreview.Visible = false;
                    btnConfirmAdd.Visible = false;
                    return;
                }
            }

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
                    if (!string.Equals(acc.CustomerName, fullName, StringComparison.OrdinalIgnoreCase))
                    {
                        ShowSuccessMessage($"Account verified! Verified Name is '{acc.CustomerName}'. Click 'Add Beneficiary' to proceed.");
                    }
                    else
                    {
                        ShowSuccessMessage("Account verified successfully! Click 'Add Beneficiary' to proceed.");
                    }

                    btnConfirmAdd.Visible = true;
                    btnVerifyAccount.Visible = false;
                    ViewState["VerifiedAccountNumber"] = accNum;
                }
                else
                {
                    ShowErrorMessage($"Target account status is '{acc.Status}'. Only active accounts can be registered.");
                    btnConfirmAdd.Visible = false;
                }
            }
            else
            {
                ShowErrorMessage("Account not found. Please review the account number.");
                pnlVerifyPreview.Visible = false;
                btnConfirmAdd.Visible = false;
            }
        }

        protected void btnConfirmAdd_Click(object sender, EventArgs e)
        {
            Page.Validate("AddBeneficiaryGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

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
                ShowErrorMessage("Please verify the target account number first.");
                ResetVerificationState();
                return;
            }

            // 2. Mismatch/Tamper check: if they changed the account number after verifying
            if (verifiedStateAccNum != accNum)
            {
                ShowErrorMessage("Account number was modified after verification. Please verify again.");
                ResetVerificationState();
                return;
            }

            // 3. Check matching account numbers
            if (accNum != confirmAccNum)
            {
                ShowErrorMessage("Account number and confirm account number do not match.");
                ResetVerificationState();
                return;
            }

            // 4. Validate fields are not empty
            if (string.IsNullOrEmpty(ifsc))
            {
                ShowErrorMessage("Please enter the IFSC code.");
                ResetVerificationState();
                return;
            }

            if (string.IsNullOrEmpty(fullName))
            {
                ShowErrorMessage("Please enter the full name of the payee.");
                ResetVerificationState();
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            // 5. Check real existence of the IFSC Code
            var branchRes = ApiClient.GetAsync<BranchDetailsDto>($"branches/ifsc/{ifsc}", token).GetAwaiter().GetResult();
            if (!branchRes.Success || branchRes.Data == null)
            {
                ShowErrorMessage("Invalid IFSC Code. No matching branch found.");
                ResetVerificationState();
                return;
            }

            // 6. Own account safeguard check
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            if (accountsRes.Success && accountsRes.Data != null)
            {
                if (accountsRes.Data.Any(a => a.AccountNumber == accNum))
                {
                    ShowErrorMessage("Validation violation: You cannot register your own account as a beneficiary.");
                    ResetVerificationState();
                    return;
                }
            }

            // 7. Check real existence and status of the account number
            var searchResponse = ApiClient.GetAsync<SearchAccountResult>($"accounts/search?accountNumber={accNum}", token).GetAwaiter().GetResult();
            if (!searchResponse.Success || searchResponse.Data == null)
            {
                ShowErrorMessage("Account not found. Please review the account number.");
                ResetVerificationState();
                return;
            }

            var acc = searchResponse.Data;
            if (acc.Status != "Active")
            {
                ShowErrorMessage($"Target account status is '{acc.Status}'. Only active accounts can be registered.");
                ResetVerificationState();
                return;
            }

            // 8. If everything passes, construct the payload and submit!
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
                LoadBeneficiariesList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to register beneficiary.");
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