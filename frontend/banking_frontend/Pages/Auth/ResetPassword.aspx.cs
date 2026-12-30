using System;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class ResetPassword : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                pnlError.Visible = false;

                // Attempt to auto-extract token from URL query string
                string queryToken = Request.QueryString["token"];
                if (!string.IsNullOrEmpty(queryToken))
                {
                    txtToken.Text = queryToken;
                    // Disable token editing if loaded from URL to keep UI clean
                    txtToken.ReadOnly = true;
                    txtToken.Enabled = false;
                }
            }
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;

            string token = txtToken.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(password))
            {
                ShowErrorMessage("Verification token and security password are required.");
                return;
            }

            if (password != confirmPassword)
            {
                ShowErrorMessage("Passwords do not match.");
                return;
            }

            // Enforce password criteria
            if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            {
                ShowErrorMessage("Password must be at least 8 characters long, contain at least one uppercase letter and one digit.");
                return;
            }

            var payload = new ResetRequestPayload
            {
                Token = token,
                NewPassword = password
            };

            // Call reset-password endpoint
            var response = ApiClient.PostAsync<ResetRequestPayload, object>("auth/reset-password", payload).GetAwaiter().GetResult();

            if (response.Success)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx?reset=true");
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Failed to reset password. The token may be invalid or expired.");
            }
        }

        private void ShowErrorMessage(string message)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(message);
        }
    }
}