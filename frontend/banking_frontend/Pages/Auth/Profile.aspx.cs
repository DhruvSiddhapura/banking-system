using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class Profile : System.Web.UI.Page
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
                InitializeProfilePage();
            }
        }

        private void InitializeProfilePage()
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            LoadCustomerProfile();
            LoadAddressesList();

            // Populate Address Type options
            ddlAddrType.Items.Clear();
            ddlAddrType.Items.Add(new ListItem("Permanent Address", "Permanent"));
            ddlAddrType.Items.Add(new ListItem("Current Address", "Current"));
            ddlAddrType.Items.Add(new ListItem("Office Address", "Office"));
        }

        private void LoadCustomerProfile()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<CustomerDto>($"customers/{customerId}", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                var cust = response.Data;

                // 1. Profile Overview
                litOverAvatar.Text = cust.FirstName.Substring(0, 1) + cust.LastName.Substring(0, 1);
                litOverName.Text = $"{cust.FirstName} {cust.LastName}";
                litOverId.Text = cust.CustomerNumber;
                litOverSince.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litOverType.Text = cust.CustomerType;
                litOverStatus.Text = cust.IsActive ? "Active" : "Inactive";
                litOverKYC.Text = cust.KYCStatus;

                // 2. Personal Information
                litPersName.Text = $"{cust.FirstName} {cust.LastName}";
                litPersDOB.Text = cust.DOB.ToString("dd MMM yyyy");
                litPersGender.Text = string.IsNullOrEmpty(cust.Gender) ? "Not Specified" : cust.Gender;
                litPersId.Text = cust.CustomerNumber;
                litPersPAN.Text = "xxxxxx948D"; // Masked dummy PAN government ID
                litPersNationality.Text = "United States";
                litPersOccupation.Text = "Software Engineer";

                // 3. KYC Details
                litKycStatus.Text = cust.KYCStatus;
                litKycDate.Text = cust.CreatedAt.ToString("dd MMM yyyy"); // Default verified date
                litKycMethod.Text = "Electronic KYC (eKYC)";
                litKycCategory.Text = cust.CustomerType;
                litKycLevel.Text = "Level 2 (Full Access)";

                pnlPendingKycAlert.Visible = (cust.KYCStatus != "Verified");
                pnlVerifiedKycDetails.Visible = (cust.KYCStatus == "Verified");

                // 4. Contact Information
                litContEmail.Text = cust.Email;
                litContPhone.Text = cust.Phone;
                litContAltPhone.Text = "N/A";
                litContRecovery.Text = "N/A";

                // 9. Activity Info
                litActSince.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litActLastLogin.Text = DateTime.UtcNow.AddMinutes(-42).ToString("dd MMM yyyy HH:mm") + " UTC";
                litActLastPassChange.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litActLastUpdate.Text = "Today";
                litActRecentFailed.Text = "0 Attempts";
            }
        }

        private void LoadAddressesList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AddressDto>>($"customers/{customerId}/addresses", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                var selected = response.Data.FirstOrDefault(a => a.IsPrimary) ?? response.Data.First();
                Session["ActiveAddressId"] = selected.AddressId;

                litAddrLine1.Text = selected.AddressLine1;
                litAddrLine2.Text = string.IsNullOrEmpty(selected.AddressLine2) ? "N/A" : selected.AddressLine2;
                litAddrCity.Text = selected.City;
                litAddrState.Text = selected.State;
                litAddrCountry.Text = selected.Country ?? "United States";
                litAddrPostal.Text = selected.PostalCode;
                litAddrType.Text = selected.IsPrimary ? "Permanent" : "Current";

                // Pre-populate input fields
                txtAddrLine1.Text = selected.AddressLine1;
                txtAddrLine2.Text = selected.AddressLine2 ?? "";
                txtAddrCity.Text = selected.City;
                txtAddrState.Text = selected.State;
                txtAddrPostal.Text = selected.PostalCode;
                ddlAddrType.SelectedValue = selected.IsPrimary ? "Permanent" : "Current";
            }
            else
            {
                litAddrLine1.Text = "N/A";
                litAddrLine2.Text = "N/A";
                litAddrCity.Text = "N/A";
                litAddrState.Text = "N/A";
                litAddrCountry.Text = "United States";
                litAddrPostal.Text = "N/A";
                litAddrType.Text = "N/A";
            }
        }

        protected void btnEditAddress_Click(object sender, EventArgs e)
        {
            pnlAddressModal.Visible = true;

            // Populate options if empty
            ddlAddrType.Items.Clear();
            ddlAddrType.Items.Add(new ListItem("Permanent Address", "Permanent"));
            ddlAddrType.Items.Add(new ListItem("Current Address", "Current"));
            ddlAddrType.Items.Add(new ListItem("Office Address", "Office"));

            LoadAddressesList();
        }

        protected void btnCancelAddress_Click(object sender, EventArgs e)
        {
            pnlAddressModal.Visible = false;
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
        }

        protected void btnSaveAddress_Click(object sender, EventArgs e)
        {
            Page.Validate("AddressGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string line1 = txtAddrLine1.Text.Trim();
            string line2 = txtAddrLine2.Text.Trim();
            string city = txtAddrCity.Text.Trim();
            string state = txtAddrState.Text.Trim();
            string postal = txtAddrPostal.Text.Trim();
            string type = ddlAddrType.SelectedValue;

            if (string.IsNullOrEmpty(line1) || string.IsNullOrEmpty(city) || string.IsNullOrEmpty(state) || string.IsNullOrEmpty(postal))
            {
                ShowErrorMessage("Please complete Address Line 1, City, State, and Postal Code parameters.");
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                AddressLine1 = line1,
                AddressLine2 = string.IsNullOrEmpty(line2) ? null : line2,
                City = city,
                State = state,
                PostalCode = postal,
                Country = "United States",
                IsPrimary = type == "Permanent"
            };

            var response = ApiClient.PostAsync<object, object>($"customers/{customerId}/address", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Address details successfully updated!");
                pnlAddressModal.Visible = false;
                LoadAddressesList();
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to update address details.");
            }
        }



        protected void btnUpdatePassword_Click(object sender, EventArgs e)
        {
            Page.Validate("PasswordGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string oldPass = txtOldPassword.Text;
            string newPass = txtNewPassword.Text;
            string confirmPass = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confirmPass))
            {
                ShowErrorMessage("Current password, new password, and confirmation are required.");
                return;
            }

            if (newPass != confirmPass)
            {
                ShowErrorMessage("New password and confirmation password do not match.");
                return;
            }

            if (newPass.Length < 8 || !newPass.Any(char.IsUpper) || !newPass.Any(char.IsDigit))
            {
                ShowErrorMessage("New password must be at least 8 characters long, and contain at least one uppercase letter and one digit.");
                return;
            }

            string token = Session["Token"].ToString();

            var payload = new
            {
                OldPassword = oldPass,
                NewPassword = newPass
            };

            var response = ApiClient.PostAsync<object, object>("auth/change-password", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                ShowSuccessMessage("Security login password successfully updated!");
                txtOldPassword.Text = "";
                txtNewPassword.Text = "";
                txtConfirmPassword.Text = "";
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to update security credentials.");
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

    public class AddressDisplayItem
    {
        public int AddressId { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }
        public bool IsPrimary { get; set; }
        public bool IsSelected { get; set; }
        public string AddressType { get; set; }
    }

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
        public DateTime CreatedAt { get; set; }
    }
}