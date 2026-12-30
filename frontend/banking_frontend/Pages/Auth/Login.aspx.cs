using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Auth
{
    public partial class Login : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Clear any existing session
                Session.Clear();

                // Process redirect notifications
                string registered = Request.QueryString["registered"];
                string reset = Request.QueryString["reset"];
                string reason = Request.QueryString["reason"];
                string error = Request.QueryString["error"];

                if (registered == "true")
                {
                    ShowInfoMessage("Registration successful! You can now log in securely.", "success");
                }
                else if (reset == "true")
                {
                    ShowInfoMessage("Password successfully reset! Please sign in.", "success");
                }
                else if (reason == "timeout")
                {
                    ShowInfoMessage("Session expired due to inactivity. Please log in again.", "info");
                }
                else if (error == "unauthorized")
                {
                    ShowErrorMessage("Access denied. Please sign in with authorized credentials.");
                }
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            pnlError.Visible = false;
            pnlMessage.Visible = false;

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowErrorMessage("Please enter both username and password.");
                return;
            }

            // Call login endpoint
            var payload = new LoginRequestPayload { Username = username, Password = password };
            var response = ApiClient.PostAsync<LoginRequestPayload, AuthResultResponse>("auth/login", payload).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                // Retrieve user session info
                string token = response.Data.AccessToken;
                var sessionResponse = ApiClient.GetAsync<CurrentUserResponse>("auth/sessions/current", token).GetAwaiter().GetResult();

                if (sessionResponse.Success && sessionResponse.Data != null)
                {
                    // Establish server session
                    Session["Token"] = token;
                    Session["RefreshToken"] = response.Data.RefreshToken;
                    Session["UserId"] = sessionResponse.Data.UserId;
                    Session["UserName"] = sessionResponse.Data.Username;
                    Session["UserRole"] = sessionResponse.Data.Role;
                    Session["CustomerId"] = sessionResponse.Data.CustomerId;

                    // Redirect based on user authorization role
                    string role = sessionResponse.Data.Role;
                    if (role == "Admin" || role == "Auditor")
                    {
                        Response.Redirect("~/Pages/Admin/AdminDashboard.aspx");
                    }
                    else
                    {
                        Response.Redirect("~/Pages/Auth/Dashboard.aspx");
                    }
                }
                else
                {
                    ShowErrorMessage(sessionResponse.Message ?? "Failed to initialize secure session details.");
                }
            }
            else
            {
                ShowErrorMessage(response.Message ?? "Invalid username or password credentials.");
            }
        }

        private void ShowErrorMessage(string message)
        {
            pnlError.Visible = true;
            litErrorMsg.Text = HttpUtility.HtmlEncode(message);
        }

        private void ShowInfoMessage(string message, string alertType)
        {
            pnlMessage.Visible = true;
            litInfoMsg.Text = HttpUtility.HtmlEncode(message);

            // Clean up alert class
            pnlMessage.CssClass = "alert-custom";
            if (alertType == "success")
            {
                pnlMessage.CssClass += " alert-custom-success";
            }
            else
            {
                pnlMessage.CssClass += " alert-custom-info";
            }
        }
    }
}