using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class ForgotPassword : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Show only Panel 1 initially
                ShowPanel(1);
            }
        }

        // -------------------------------------------------------
        // STEP 1: Send OTP to email
        // -------------------------------------------------------
        protected void btnSendOtp_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;

            string email = txtEmail.Text.Trim();
            if (string.IsNullOrEmpty(email))
            {
                ShowError(pnlError, litErrorMsg, "Please enter your registered email address.");
                return;
            }

            // Call backend forgot-password endpoint — returns the reset token on success
            var payload = new ForgotRequestPayload { Email = email };
            var response = ApiClient.PostAsync<ForgotRequestPayload, ForgotPasswordApiResponse>("auth/forgot-password", payload).GetAwaiter().GetResult();

            if (!response.Success || response.Data == null)
            {
                ShowError(pnlError, litErrorMsg, response.Message ?? "No account found with this email address.");
                return;
            }

            // Backend returns the reset token in the AccessToken field (see AuthService.ForgotPasswordAsync)
            string resetToken = response.Data.AccessToken;
            if (string.IsNullOrEmpty(resetToken))
            {
                ShowError(pnlError, litErrorMsg, "Failed to generate a verification code. Please try again.");
                return;
            }

            // Generate a 6-digit numeric OTP from the token
            string otp = GenerateOtp(resetToken);

            // Store in session for verification
            Session["PwdResetToken"] = resetToken;
            Session["PwdResetOTP"]   = otp;
            Session["PwdResetEmail"] = email;

            // Send OTP email via SMTP
            string subject = "Apex Bank - Forgot Password OTP";
            string body = BuildOtpEmailBody(email, otp);
            bool sent = EmailSender.SendEmail(email, subject, body);

            if (!sent)
            {
                ShowError(pnlOtpError, litOtpErrorMsg, "SMTP delivery failed. Your verification code was written to 'App_Data/Logs/verification_emails.log'.");
            }

            // Show Panel 2 with masked email
            litMaskedEmail.Text = HttpUtility.HtmlEncode(MaskEmail(email));
            ShowPanel(2);
        }

        // -------------------------------------------------------
        // STEP 2: Verify OTP
        // -------------------------------------------------------
        protected void btnVerifyOtp_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlOtpError.Visible = false;

            string enteredOtp = txtOtp.Text.Trim();
            string storedOtp  = Session["PwdResetOTP"]?.ToString();

            if (string.IsNullOrEmpty(storedOtp))
            {
                ShowError(pnlOtpError, litOtpErrorMsg, "Your session has expired. Please start over.");
                ShowPanel(1);
                return;
            }

            if (enteredOtp != storedOtp)
            {
                ShowError(pnlOtpError, litOtpErrorMsg, "Invalid verification code. Please check your email and try again.");
                ShowPanel(2);
                return;
            }

            // OTP verified — advance to Panel 3
            ShowPanel(3);
        }

        // -------------------------------------------------------
        // STEP 3: Update Password
        // -------------------------------------------------------
        protected void btnUpdatePassword_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlResetError.Visible = false;

            string resetToken   = Session["PwdResetToken"]?.ToString();
            string newPassword  = txtNewPassword.Text;
            string confirmPassword = txtConfirmNewPassword.Text;

            if (string.IsNullOrEmpty(resetToken))
            {
                ShowError(pnlResetError, litResetErrorMsg, "Session expired. Please start the password recovery process again.");
                ShowPanel(1);
                return;
            }

            if (newPassword != confirmPassword)
            {
                ShowError(pnlResetError, litResetErrorMsg, "Passwords do not match.");
                ShowPanel(3);
                return;
            }

            // Enforce password policy (same as ResetPassword.aspx.cs)
            if (newPassword.Length < 8 || !newPassword.Any(char.IsUpper) || !newPassword.Any(char.IsDigit))
            {
                ShowError(pnlResetError, litResetErrorMsg, "Password must be at least 8 characters long, contain at least one uppercase letter and one digit.");
                ShowPanel(3);
                return;
            }

            var payload = new ResetRequestPayload
            {
                Token       = resetToken,
                NewPassword = newPassword
            };

            var response = ApiClient.PostAsync<ResetRequestPayload, object>("auth/reset-password", payload).GetAwaiter().GetResult();

            if (response.Success)
            {
                // Clear session keys
                Session.Remove("PwdResetToken");
                Session.Remove("PwdResetOTP");
                Session.Remove("PwdResetEmail");

                Response.Redirect("~/Pages/Auth/Login.aspx?reset=true");
            }
            else
            {
                ShowError(pnlResetError, litResetErrorMsg, response.Message ?? "Failed to reset password. The code may have expired. Please start over.");
                ShowPanel(3);
            }
        }

        // -------------------------------------------------------
        // Helpers
        // -------------------------------------------------------

        private void ShowPanel(int step)
        {
            pnlForm.Visible          = (step == 1);
            pnlVerifyOtp.Visible     = (step == 2);
            pnlResetPassword.Visible = (step == 3);
        }

        private void ShowError(Panel panel, Literal literal, string message)
        {
            panel.Visible  = true;
            literal.Text   = HttpUtility.HtmlEncode(message);
        }

        /// <summary>
        /// Derives a deterministic 6-digit numeric OTP from the reset token GUID.
        /// </summary>
        private string GenerateOtp(string token)
        {
            // Use the absolute value of the token's hash, take 6 digits
            int hash = Math.Abs(token.GetHashCode());
            return (hash % 1000000).ToString("D6");
        }

        /// <summary>
        /// Masks an email address for display: e.g. "dhruv@gmail.com" → "dh***@gmail.com"
        /// </summary>
        private string MaskEmail(string email)
        {
            int atIndex = email.IndexOf('@');
            if (atIndex <= 2) return email;
            string local  = email.Substring(0, atIndex);
            string domain = email.Substring(atIndex);
            string masked = local.Substring(0, 2) + new string('*', Math.Max(local.Length - 2, 3));
            return masked + domain;
        }

        /// <summary>
        /// Builds a clean one-line OTP email body.
        /// </summary>
        private string BuildOtpEmailBody(string email, string otp)
        {
            return $"<div style='font-family: Arial, sans-serif; font-size: 16px; color: #111827; padding: 10px;'><strong>Apex Bank:</strong> Your OTP for forgot password is <strong style='color: #2563eb;'>{otp}</strong>.</div>";
        }
    }

    // DTO for the forgot-password API response (AccessToken holds the reset token)
    public class ForgotPasswordApiResponse
    {
        public bool   Success     { get; set; }
        public string Message     { get; set; }
        public string AccessToken { get; set; }
    }
}