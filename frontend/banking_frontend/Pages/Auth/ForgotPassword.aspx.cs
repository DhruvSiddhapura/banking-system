using System;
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
                pnlError.Visible = false;
                pnlForm.Visible = true;
                pnlSuccess.Visible = false;
            }
        }

        protected void btnSendRequest_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrEmpty(email))
            {
                ShowErrorMessage("Please enter your registered email address.");
                return;
            }

            var payload = new ForgotRequestPayload { Email = email };

            // Execute request
            var response = ApiClient.PostAsync<ForgotRequestPayload, object>("auth/forgot-password", payload).GetAwaiter().GetResult();

            if (response.Success)
            {
                // Switch panel views
                pnlForm.Visible = false;
                pnlSuccess.Visible = true;
            }
            else
            {
                ShowErrorMessage(response.Message ?? "No account was found matching this email address.");
            }
        }

        private void ShowErrorMessage(string message)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(message);
        }
    }
}