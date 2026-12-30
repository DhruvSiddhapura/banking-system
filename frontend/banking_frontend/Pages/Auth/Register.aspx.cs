using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class Register : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                pnlError.Visible = false;
            }
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;

            // Step 1 parameters
            string username = txtUsername.Text.Trim();
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            // Step 2 parameters
            string firstName = txtFirstName.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string gender = ddlGender.SelectedValue;
            string dobStr = txtDOB.Text;
            string phone = txtPhone.Text.Trim();
            string customerType = ddlCustomerType.SelectedValue;
            string line1 = txtAddrLine1.Text.Trim();
            string line2 = txtAddrLine2.Text.Trim();
            string city = txtAddrCity.Text.Trim();
            string state = txtAddrState.Text.Trim();
            string postal = txtAddrPostal.Text.Trim();
            string type = ddlAddrType.SelectedValue;

            // Step 3 parameters
            string accountType = ddlAccountType.SelectedValue;
            string depositStr = txtInitialDeposit.Text;
            string currency = "INR";
            string panNumber = txtPAN.Text.Trim();
            string aadhaarNumber = txtAadhaar.Text.Trim();
            string drivingLicenceNumber = txtDrivingLicence.Text.Trim();
            string passportNumber = txtPassport.Text.Trim();

            // Server-side validation checks
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName) || string.IsNullOrEmpty(dobStr) ||
                string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(depositStr) || string.IsNullOrEmpty(line1) ||
                string.IsNullOrEmpty(city) || string.IsNullOrEmpty(state) || string.IsNullOrEmpty(postal) ||
                string.IsNullOrEmpty(panNumber) || string.IsNullOrEmpty(aadhaarNumber))
            {
                ShowErrorMessage("All required fields, including PAN and Aadhaar numbers, must be completed.");
                return;
            }

            if (panNumber.Length != 10)
            {
                ShowErrorMessage("PAN Number must be exactly 10 characters long.");
                return;
            }

            if (aadhaarNumber.Length != 12 || !aadhaarNumber.All(char.IsDigit))
            {
                ShowErrorMessage("Aadhaar Number must be exactly 12 digits.");
                return;
            }

            if (password != confirmPassword)
            {
                ShowErrorMessage("Passwords do not match.");
                return;
            }

            // Enforce password criteria on server side
            if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            {
                ShowErrorMessage("Password must be at least 8 characters long, contain at least one uppercase letter and one digit.");
                return;
            }

            // Parse Date of Birth
            if (!DateTime.TryParse(dobStr, out DateTime dob))
            {
                ShowErrorMessage("Please enter a valid Date of Birth.");
                return;
            }

            // Parse Initial Deposit
            if (!decimal.TryParse(depositStr, out decimal initialDeposit) || initialDeposit < 100)
            {
                ShowErrorMessage("Initial deposit must be a valid number of at least \u20B9100.");
                return;
            }

            // Generate OTP
            string otpCode = new Random().Next(100000, 999999).ToString();

            // Build dynamic registration payload
            var payload = new
            {
                Username = username,
                Email = email,
                Password = password,
                FirstName = firstName,
                LastName = lastName,
                Gender = string.IsNullOrEmpty(gender) ? null : gender,
                DOB = dob,
                Phone = phone,
                CustomerType = customerType,
                AccountType = accountType,
                InitialDeposit = initialDeposit,
                Currency = currency,
                AddressLine1 = line1,
                AddressLine2 = string.IsNullOrEmpty(line2) ? null : line2,
                City = city,
                State = state,
                PostalCode = postal,
                Country = "United States",
                AddressType = type,
                PanNumber = panNumber,
                AadhaarNumber = aadhaarNumber,
                DrivingLicenceNumber = string.IsNullOrEmpty(drivingLicenceNumber) ? null : drivingLicenceNumber,
                PassportNumber = string.IsNullOrEmpty(passportNumber) ? null : passportNumber
            };

            // Store in Session
            Session["RegisterPayload"] = payload;
            Session["RegisterOTP"] = otpCode;

            // Send Verification Email
            string subject = "Apex Bank - Registration OTP";
            string body = $@"<div style='font-family: Arial, sans-serif; font-size: 16px; color: #111827; padding: 10px;'><strong>Apex Bank:</strong> Your OTP for registration is <strong style='color: #2563eb;'>{otpCode}</strong>.</div>";

            bool emailSent = EmailSender.SendEmail(email, subject, body);

            // Toggle Panels visibility
            pnlFormSteps.Visible = false;
            pnlOtpVerification.Visible = true;
            litEmailSent.Text = HttpUtility.HtmlEncode(email);

            if (!emailSent)
            {
                ShowSuccessFeedback("Registration initialized! Since the SMTP server is not fully configured, your verification code has been written to the developer debug log: 'verification_emails.log' inside your artifacts folder.");
            }
            else
            {
                ShowSuccessFeedback("Verification code sent! Please check your email inbox (and spam folder) for the 6-digit verification code.");
            }
        }

        protected void btnVerifyOtp_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;
            pnlSuccess.Visible = false;

            string enteredCode = txtOtpCode.Text.Trim();
            string correctCode = Session["RegisterOTP"]?.ToString();

            if (string.IsNullOrEmpty(correctCode) || Session["RegisterPayload"] == null)
            {
                ShowErrorMessage("Verification session expired. Please refresh the page and try again.");
                return;
            }

            if (enteredCode != correctCode)
            {
                ShowErrorMessage("Invalid verification OTP code. Please check your email and try again.");
                return;
            }

            // OTP verified! Submit registration payload to backend API
            var payload = Session["RegisterPayload"];
            var response = ApiClient.PostAsync<object, object>("auth/register", payload).GetAwaiter().GetResult();

            if (response.Success)
            {
                // Clear session state
                Session["RegisterPayload"] = null;
                Session["RegisterOTP"] = null;
                Response.Redirect("~/Pages/Auth/Login.aspx?registered=true");
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Registration failed. Please verify your details and try again.");
            }
        }

        private void ShowErrorMessage(string message)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(message);
        }

        private void ShowSuccessFeedback(string message)
        {
            pnlSuccess.Visible = true;
            litSuccessMsg.Text = HttpUtility.HtmlEncode(message);
        }
    }
}