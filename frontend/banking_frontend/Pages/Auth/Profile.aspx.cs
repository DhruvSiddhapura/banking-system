using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class CustomerProfile : System.Web.UI.Page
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

            var response = ApiClient.GetAsync<CustomerDto>("customers/" + customerId, token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                var cust = response.Data;

                // 1. Profile Overview
                litOverAvatar.Text = cust.FirstName.Substring(0, 1) + cust.LastName.Substring(0, 1);
                litOverName.Text = cust.FirstName + " " + cust.LastName;
                litOverSince.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litOverType.Text = cust.CustomerType;
                litOverKYC.Text = cust.KYCStatus;

                // 2. Personal Information
                litPersName.Text = cust.FirstName + " " + cust.LastName;
                litPersDOB.Text = cust.DOB.ToString("dd MMM yyyy");
                litPersGender.Text = string.IsNullOrEmpty(cust.Gender) ? "Not Specified" : cust.Gender;
                litPersId.Text = !string.IsNullOrWhiteSpace(cust.CustomerNumber)
                    ? "<span style='font-family: monospace;'>" + HttpUtility.HtmlEncode(cust.CustomerNumber.Trim()) + "</span>"
                    : "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";

                // PAN Card Number (Hold to reveal)
                if (!string.IsNullOrWhiteSpace(cust.PanNumber))
                {
                    string rawPan = cust.PanNumber.Trim();
                    string maskedPan = MaskPanNumber(rawPan);
                    litPersPAN.Text = $@"<span style=""display: inline-flex; align-items: center; gap: 8px;"">
    <span id=""lblDisplayPAN"" class=""maskable-number"" style=""font-family: monospace; letter-spacing: 0.5px;"">{HttpUtility.HtmlEncode(maskedPan)}</span>
    <button type=""button"" class=""btn-reveal-hold"" 
        data-target=""lblDisplayPAN""
        data-masked=""{HttpUtility.HtmlEncode(maskedPan)}"" 
        data-unmasked=""{HttpUtility.HtmlEncode(rawPan)}"" 
        title=""Click and hold to reveal PAN number"">
        <i class=""fa-solid fa-eye""></i> <span class=""reveal-text"">Reveal</span>
    </button>
</span>";
                }
                else
                {
                    litPersPAN.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                }

                // Driving License Number
                if (!string.IsNullOrWhiteSpace(cust.DrivingLicenceNumber))
                {
                    litPersDrivingLicense.Text = "<span style='font-family: monospace;'>" + MaskDocumentNumber(cust.DrivingLicenceNumber) + "</span>";
                }
                else
                {
                    litPersDrivingLicense.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                }

                litPersNationality.Text = "India";
                litPersOccupation.Text = "Software Engineer";

                // 3. KYC Details
                litKycStatus.Text = cust.KYCStatus;
                litKycDate.Text = cust.CreatedAt.ToString("dd MMM yyyy"); // Default verified date
                litKycMethod.Text = "Electronic KYC (eKYC)";
                litKycCategory.Text = cust.CustomerType;

                pnlPendingKycAlert.Visible = (cust.KYCStatus != "Verified");
                pnlVerifiedKycDetails.Visible = (cust.KYCStatus == "Verified");

                // 4. Contact Information
                litContEmail.Text = cust.Email;
                litContPhone.Text = cust.Phone;
                litContAltPhone.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litContRecovery.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";

                // 9. Activity Info
                litActSince.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litActLastLogin.Text = DateTime.UtcNow.AddMinutes(-42).ToString("dd MMM yyyy HH:mm") + " UTC";
                litActLastPassChange.Text = cust.CreatedAt.ToString("dd MMM yyyy");
                litActLastUpdate.Text = "Today";
                litActRecentFailed.Text = "0 Attempts";

                // Pre-populate Profile & Contact Modals
                txtProfFirstName.Text = cust.FirstName;
                txtProfLastName.Text = cust.LastName;
                txtProfDOB.Text = cust.DOB.ToString("yyyy-MM-dd");
                if (ddlProfGender.Items.FindByValue(cust.Gender) != null)
                {
                    ddlProfGender.SelectedValue = cust.Gender;
                }
                txtContEmailInput.Text = cust.Email;
                txtContPhoneInput.Text = cust.Phone;
            }
        }

        private void LoadAddressesList()
        {
            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var response = ApiClient.GetAsync<List<AddressDto>>("customers/" + customerId + "/addresses", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null && response.Data.Count > 0)
            {
                var selected = response.Data.FirstOrDefault(a => a.IsPrimary) ?? response.Data.First();
                Session["ActiveAddressId"] = selected.AddressId;

                litAddrLine1.Text = selected.AddressLine1;
                litAddrLine2.Text = string.IsNullOrEmpty(selected.AddressLine2) ? "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>" : selected.AddressLine2;
                litAddrCity.Text = selected.City;
                litAddrState.Text = selected.State;
                litAddrCountry.Text = string.IsNullOrEmpty(selected.Country) ? "India" : selected.Country;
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
                litAddrLine1.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litAddrLine2.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litAddrCity.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litAddrState.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litAddrCountry.Text = "India";
                litAddrPostal.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
                litAddrType.Text = "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
            }
        }

        protected void btnOpenAddressModal_Click(object sender, EventArgs e)
        {
            pnlAddressModal.Visible = true;
            updAddressModal.Update();
        }

        protected void btnCancelAddressModal_Click(object sender, EventArgs e)
        {
            pnlAddressModal.Visible = false;
            updAddressModal.Update();
        }

        protected void btnOpenProfileModal_Click(object sender, EventArgs e)
        {
            pnlProfileModal.Visible = true;
            updProfileModal.Update();
        }

        protected void btnCancelProfileModal_Click(object sender, EventArgs e)
        {
            pnlProfileModal.Visible = false;
            updProfileModal.Update();
        }

        protected void btnOpenContactModal_Click(object sender, EventArgs e)
        {
            pnlContactModal.Visible = true;
            updContactModal.Update();
        }

        protected void btnCancelContactModal_Click(object sender, EventArgs e)
        {
            pnlContactModal.Visible = false;
            updContactModal.Update();
        }

        protected void btnSaveAddress_Click(object sender, EventArgs e)
        {
            Page.Validate("AddressGroup");
            if (!Page.IsValid)
            {
                updAddressModal.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string line1 = txtAddrLine1.Text.Trim();
            string line2 = txtAddrLine2.Text.Trim();
            string city = txtAddrCity.Text.Trim();
            string state = txtAddrState.Text.Trim();
            string postal = txtAddrPostal.Text.Trim();
            string type = ddlAddrType.SelectedValue;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var payload = new
            {
                AddressLine1 = line1,
                AddressLine2 = string.IsNullOrEmpty(line2) ? null : line2,
                City = city,
                State = state,
                PostalCode = postal,
                Country = "India",
                IsPrimary = type == "Permanent"
            };

            var response = ApiClient.PostAsync<object, object>("customers/" + customerId + "/address", payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                LoadAddressesList();
                pnlAddressModal.Visible = false;
                updProfileDisplay.Update();
                updAddressModal.Update();
            }
            else
            {
                cvAddrError.IsValid = false;
                cvAddrError.ErrorMessage = response.Message ?? "Failed to update address details.";
                updAddressModal.Update();
            }
        }

        protected void btnSaveProfile_Click(object sender, EventArgs e)
        {
            Page.Validate("ProfileGroup");
            if (!Page.IsValid)
            {
                updProfileModal.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string firstName = txtProfFirstName.Text.Trim();
            string lastName = txtProfLastName.Text.Trim();
            string gender = ddlProfGender.SelectedValue;
            DateTime dob;
            if (!DateTime.TryParse(txtProfDOB.Text, out dob) || dob > DateTime.Today || dob < new DateTime(1900, 1, 1))
            {
                cvProfDOB.IsValid = false;
                cvProfDOB.ErrorMessage = "Please provide a valid date of birth.";
                updProfileModal.Update();
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var getRes = ApiClient.GetAsync<CustomerDto>("customers/" + customerId, token).GetAwaiter().GetResult();
            string email = (getRes.Data != null && getRes.Data.Email != null) ? getRes.Data.Email : "";
            string phone = (getRes.Data != null && getRes.Data.Phone != null) ? getRes.Data.Phone : "";
            string kyc = (getRes.Data != null && !string.IsNullOrEmpty(getRes.Data.KYCStatus)) ? getRes.Data.KYCStatus : "Verified";

            var payload = new
            {
                FirstName = firstName,
                LastName = lastName,
                Gender = gender,
                DOB = dob,
                Email = email,
                Phone = phone,
                KYCStatus = kyc
            };

            var response = ApiClient.PutAsync<object, object>("customers/" + customerId, payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                LoadCustomerProfile();
                pnlProfileModal.Visible = false;
                updProfileDisplay.Update();
                updProfileModal.Update();
            }
            else
            {
                cvProfError.IsValid = false;
                cvProfError.ErrorMessage = response.Message ?? "Failed to update profile details.";
                updProfileModal.Update();
            }
        }

        protected void btnSaveContact_Click(object sender, EventArgs e)
        {
            Page.Validate("ContactGroup");
            if (!Page.IsValid)
            {
                updContactModal.Update();
                return;
            }

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string email = txtContEmailInput.Text.Trim();
            string phone = txtContPhoneInput.Text.Trim();

            if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"))
            {
                revContEmail.IsValid = false;
                updContactModal.Update();
                return;
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[0-9]{10}$"))
            {
                revContPhone.IsValid = false;
                updContactModal.Update();
                return;
            }

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            var getRes = ApiClient.GetAsync<CustomerDto>("customers/" + customerId, token).GetAwaiter().GetResult();
            var cust = getRes.Data;

            var payload = new
            {
                FirstName = (cust != null && cust.FirstName != null) ? cust.FirstName : "",
                LastName = (cust != null && cust.LastName != null) ? cust.LastName : "",
                Gender = (cust != null && !string.IsNullOrEmpty(cust.Gender)) ? cust.Gender : "Not Specified",
                DOB = (cust != null) ? cust.DOB : new DateTime(1990, 1, 1),
                Email = email,
                Phone = phone,
                KYCStatus = (cust != null && !string.IsNullOrEmpty(cust.KYCStatus)) ? cust.KYCStatus : "Verified"
            };

            var response = ApiClient.PutAsync<object, object>("customers/" + customerId, payload, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                LoadCustomerProfile();
                pnlContactModal.Visible = false;
                updProfileDisplay.Update();
                updContactModal.Update();
            }
            else
            {
                cvContError.IsValid = false;
                cvContError.ErrorMessage = response.Message ?? "Failed to update contact credentials.";
                updContactModal.Update();
            }
        }



        protected void btnUpdatePassword_Click(object sender, EventArgs e)
        {
            cvOldPassword.IsValid = true;
            cvOldPassword.ErrorMessage = "";
            pnlSuccess.Visible = false;
            pnlError.Visible = false;
            pnlPassSuccess.Visible = false;

            Page.Validate("PasswordGroup");
            if (!Page.IsValid)
            {
                updPasswordSection.Update();
                return;
            }

            string oldPass = txtOldPassword.Text;
            string newPass = txtNewPassword.Text;
            string confirmPass = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confirmPass))
            {
                updPasswordSection.Update();
                return;
            }

            if (newPass != confirmPass)
            {
                cvConfirmPassword.IsValid = false;
                updPasswordSection.Update();
                return;
            }

            if (newPass.Length < 8 || !newPass.Any(char.IsUpper) || !newPass.Any(char.IsDigit))
            {
                revNewPassword.IsValid = false;
                updPasswordSection.Update();
                return;
            }

            string token = Session["Token"] != null ? Session["Token"].ToString() : "";

            var payload = new
            {
                OldPassword = oldPass,
                NewPassword = newPass
            };

            var response = ApiClient.PostAsync<object, AuthResultResponse>("auth/change-password", payload, token).GetAwaiter().GetResult();

            if (response.Success && (response.Data == null || response.Data.Success))
            {
                pnlPassSuccess.Visible = true;
                litPassSuccess.Text = "Security login password successfully updated!";
                txtOldPassword.Text = "";
                txtNewPassword.Text = "";
                txtConfirmPassword.Text = "";
                cvOldPassword.IsValid = true;
            }
            else
            {
                pnlPassSuccess.Visible = false;
                cvOldPassword.IsValid = false;
                string backendMsg = response.Data != null && !string.IsNullOrEmpty(response.Data.Message) 
                    ? response.Data.Message 
                    : response.Message;
                cvOldPassword.ErrorMessage = (!string.IsNullOrEmpty(backendMsg) && !backendMsg.StartsWith("API request failed", StringComparison.OrdinalIgnoreCase))
                    ? backendMsg
                    : "Current password did not match.";
            }

            updPasswordSection.Update();
        }

        private string MaskPanNumber(string pan)
        {
            if (string.IsNullOrWhiteSpace(pan)) return "";
            pan = pan.Trim();
            if (pan.Length == 10)
            {
                return "XXXXX" + pan.Substring(5);
            }
            if (pan.Length <= 4) return pan;
            return new string('X', pan.Length - 4) + pan.Substring(pan.Length - 4);
        }

        private string MaskDocumentNumber(string num)
        {
            if (string.IsNullOrWhiteSpace(num)) return "<span style='color: var(--text-muted); font-style: italic;'>Not Provided</span>";
            num = num.Trim();
            if (num.Length <= 4) return num;
            return new string('X', num.Length - 4) + num.Substring(num.Length - 4);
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
        public string PanNumber { get; set; }
        public string AadhaarNumber { get; set; }
        public string DrivingLicenceNumber { get; set; }
        public string PassportNumber { get; set; }
    }
}