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
            string subject = "Apex Trust — Password Reset Code";
            string body = BuildOtpEmailBody(email, otp);
            bool sent = EmailSender.SendEmail(email, subject, body);

            if (!sent)
            {
                ShowError(pnlError, litErrorMsg, "Failed to send the verification email. Please check your email address and try again.");
                return;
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
        /// Builds a clean HTML OTP email body.
        /// </summary>
        private string BuildOtpEmailBody(string email, string otp)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='utf-8'>
  <meta name='viewport' content='width=device-width, initial-scale=1'>
</head>
<body style='margin:0;padding:0;background:#0c0c0e;font-family:Inter,Arial,sans-serif;'>
  <div style='max-width:480px;margin:40px auto;background:#141416;border:1px solid rgba(255,255,255,0.08);border-radius:16px;overflow:hidden;'>
    <div style='background:linear-gradient(135deg,#1d4ed8 0%,#dc2626 100%);padding:28px 32px;text-align:center;'>
      <h1 style='margin:0;color:#fff;font-size:1.4rem;font-weight:700;letter-spacing:-0.02em;'>APEX TRUST</h1>
      <p style='margin:4px 0 0;color:rgba(255,255,255,0.75);font-size:0.8rem;letter-spacing:0.05em;text-transform:uppercase;'>Digital Banking</p>
    </div>
    <div style='padding:32px;'>
      <p style='color:#a1a1aa;font-size:0.9rem;margin:0 0 8px;'>Hello,</p>
      <h2 style='color:#f5f5f7;font-size:1.2rem;font-weight:600;margin:0 0 16px;'>Password Reset Request</h2>
      <p style='color:#a1a1aa;font-size:0.88rem;line-height:1.6;margin:0 0 24px;'>
        A password reset request was received for the account associated with <strong style='color:#f5f5f7;'>{HttpUtility.HtmlEncode(email)}</strong>. 
        Use the code below to verify your identity. This code expires in <strong style='color:#f5f5f7;'>15 minutes</strong>.
      </p>
      <div style='background:#1a1a1c;border:1px solid rgba(255,255,255,0.06);border-radius:12px;padding:24px;text-align:center;margin-bottom:24px;'>
        <p style='color:#a1a1aa;font-size:0.78rem;letter-spacing:0.08em;text-transform:uppercase;margin:0 0 10px;'>Your Verification Code</p>
        <div style='font-size:2.4rem;font-weight:700;color:#2563eb;letter-spacing:0.18em;font-family:monospace;'>{otp}</div>
      </div>
      <p style='color:#71717a;font-size:0.8rem;line-height:1.5;margin:0;'>
        If you did not request a password reset, please ignore this email. Your account remains secure.
      </p>
    </div>
    <div style='padding:20px 32px;border-top:1px solid rgba(255,255,255,0.06);text-align:center;'>
      <p style='color:#52525b;font-size:0.75rem;margin:0;'>© {DateTime.UtcNow.Year} Apex Trust Digital Banking. All rights reserved.</p>
    </div>
  </div>
</body>
</html>";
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