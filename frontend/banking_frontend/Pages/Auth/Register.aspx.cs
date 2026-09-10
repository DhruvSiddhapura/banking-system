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
            string currency = ddlCurrency.SelectedValue;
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
            string subject = "Apex Banking - Complete Your Account Registration";
            string body = $@"
                <div style='font-family: sans-serif; padding: 25px; background: #0f172a; color: #f8fafc; border-radius: 12px; max-width: 600px; margin: auto; border: 1px solid #1e293b;'>
                    <h2 style='color: #2563eb; text-align: center; margin-bottom: 20px; font-weight: 700; letter-spacing: 1px;'>APEX DIGITAL BANKING</h2>
                    <p style='font-size: 15px; line-height: 1.5;'>Hello <strong>{firstName} {lastName}</strong>,</p>
                    <p style='font-size: 15px; line-height: 1.5;'>Thank you for submitting your account application. To complete your digital registration, please verify your email address using the 6-digit One-Time Password (OTP) below:</p>
                    
                    <div style='background: rgba(37, 99, 235, 0.1); border: 2px solid rgba(37, 99, 235, 0.25); padding: 15px; border-radius: 10px; font-size: 28px; font-weight: 700; text-align: center; color: #3b82f6; letter-spacing: 8px; margin: 25px auto; max-width: 250px;'>
                        {otpCode}
                    </div>

                    <div style='background: #1e293b; padding: 15px; border-radius: 8px; margin: 20px 0;'>
                        <h3 style='color: #f8fafc; margin-top: 0; margin-bottom: 10px; font-size: 14px; text-transform: uppercase; letter-spacing: 1px;'>Application Summary:</h3>
                        <table style='width: 100%; font-size: 13px; color: #cbd5e1; border-collapse: collapse;'>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Username:</td>
                                <td style='padding: 4px 0; text-align: right;'>{username}</td>
                            </tr>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Full Name:</td>
                                <td style='padding: 4px 0; text-align: right;'>{firstName} {lastName}</td>
                            </tr>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Email:</td>
                                <td style='padding: 4px 0; text-align: right;'>{email}</td>
                            </tr>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Account Type:</td>
                                <td style='padding: 4px 0; text-align: right;'>{accountType}</td>
                            </tr>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Initial Deposit:</td>
                                <td style='padding: 4px 0; text-align: right; color: #10b981; font-weight: 600;'>{initialDeposit:C2} ({currency})</td>
                            </tr>
                            <tr>
                                <td style='padding: 4px 0; font-weight: 600;'>Phone:</td>
                                <td style='padding: 4px 0; text-align: right;'>{phone}</td>
                            </tr>
                        </table>
                    </div>

                    <p style='font-size: 12px; color: #94a3b8;'>This verification code is valid for 5 minutes. If you did not initiate this request, please contact our support team immediately.</p>
                    <hr style='border: none; border-top: 1px solid #334155; margin: 25px 0;' />
                    <p style='font-size: 11px; text-align: center; color: #64748b;'>Apex Banking Inc. &bull; Secure Digital Vault Platform</p>
                </div>";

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