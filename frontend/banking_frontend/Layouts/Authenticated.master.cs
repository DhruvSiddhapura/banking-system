using System;
using System.Text;
using System.Collections.Generic;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json;
using banking_frontend.Helpers;

namespace banking_frontend.Layouts
{
    public partial class Authenticated : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // Verify user session
                if (Session["Token"] == null)
                {
                    Response.Redirect("~/Pages/Auth/Login.aspx?reason=unauthorized");
                    return;
                }

                string token = Session["Token"].ToString();
                string refreshToken = Session["RefreshToken"]?.ToString();

                // Check if token is expired or close to expiring (within 2 minutes)
                if (IsTokenExpiredOrExpiring(token))
                {
                    if (string.IsNullOrEmpty(refreshToken))
                    {
                        Response.Redirect("~/Pages/Auth/Login.aspx?reason=timeout");
                        return;
                    }

                    // Attempt to refresh the access token
                    var payload = new RefreshRequestPayload { RefreshToken = refreshToken };
                    var response = ApiClient.PostAsync<RefreshRequestPayload, AuthResultResponse>("auth/refresh", payload).GetAwaiter().GetResult();

                    if (response.Success && response.Data != null)
                    {
                        Session["Token"] = response.Data.AccessToken;
                    }
                    else
                    {
                        // Refresh token also invalid/expired, force login
                        Session.Clear();
                        Session.Abandon();
                        Response.Redirect("~/Pages/Auth/Login.aspx?reason=timeout");
                        return;
                    }
                }

                // Render user profile credentials
                string fullName = Session["UserName"]?.ToString() ?? "User";
                litUserName.Text = fullName;

                // Extract initials from Name
                string[] nameParts = fullName.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (nameParts.Length > 1)
                {
                    litUserInitials.Text = (nameParts[0][0].ToString() + nameParts[1][0].ToString()).ToUpper();
                }
                else if (nameParts.Length > 0)
                {
                    litUserInitials.Text = nameParts[0][0].ToString().ToUpper();
                }
                else
                {
                    litUserInitials.Text = "US";
                }

                // Dynamic HRef routing for profile page depending on role
                string role = Session["UserRole"]?.ToString();
                if (role == "Admin")
                {
                    lnkUserProfile.HRef = "~/Pages/Admin/Profile.aspx";
                }
                else
                {
                    lnkUserProfile.HRef = "~/Pages/Auth/Profile.aspx";
                }

                // If customer, load account dropdown
                if (role == "Customer" && Session["CustomerId"] != null)
                {
                    LoadAccountDropdown();
                }
            }
        }

        private bool IsTokenExpiredOrExpiring(string token)
        {
            try
            {
                string[] parts = token.Split('.');
                if (parts.Length > 1)
                {
                    string payload = parts[1];
                    int padLength = 4 - (payload.Length % 4);
                    if (padLength < 4) payload += new string('=', padLength);

                    byte[] bytes = Convert.FromBase64String(payload);
                    string json = Encoding.UTF8.GetString(bytes);

                    var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                    if (dict != null && dict.ContainsKey("exp"))
                    {
                        long exp = Convert.ToInt64(dict["exp"]);
                        DateTime expTime = DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
                        // Expired if expiring within the next 2 minutes
                        return expTime < DateTime.UtcNow.AddMinutes(2);
                    }
                }
            }
            catch { }
            return true; // If parsing fails, treat as expired to trigger a refresh check
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            string refreshToken = Session["RefreshToken"]?.ToString();
            if (!string.IsNullOrEmpty(refreshToken))
            {
                try
                {
                    var payload = new { Token = refreshToken };
                    ApiClient.PostAsync<object, object>("auth/logout", payload).GetAwaiter().GetResult();
                }
                catch { }
            }

            // Reset Session
            Session.Clear();
            Session.Abandon();
            
            // Redirect to Login page
            Response.Redirect("~/Pages/Auth/Login.aspx");
        }

        protected void ddlActiveAccount_SelectedIndexChanged(object sender, EventArgs e)
        {
            Session["ActiveAccountId"] = ddlActiveAccount.SelectedValue;
            Response.Redirect(Request.RawUrl);
        }

        private void LoadAccountDropdown()
        {
            phAccountSelector.Visible = true;

            int customerId = Convert.ToInt32(Session["CustomerId"]);
            string token = Session["Token"].ToString();

            ddlActiveAccount.Items.Clear();

            // 1. Fetch normal accounts
            var accountsRes = ApiClient.GetAsync<List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
            
            // 2. Fetch Fixed Deposits
            var fdsRes = ApiClient.GetAsync<List<FDDto>>($"fds/customer/{customerId}", token).GetAwaiter().GetResult();

            string currentActiveId = Session["ActiveAccountId"]?.ToString();

            if (accountsRes.Success && accountsRes.Data != null)
            {
                foreach (var acc in accountsRes.Data)
                {
                    // Exclude closed accounts from the navbar account selector
                    if (acc.Status == "Closed") continue;

                    string text = $"{acc.AccountNumber} - {acc.AccountType} (\u20B9{acc.Balance:N2})";
                    string val = acc.AccountId.ToString();
                    ddlActiveAccount.Items.Add(new ListItem(text, val));

                    if (string.IsNullOrEmpty(currentActiveId))
                    {
                        currentActiveId = val;
                        Session["ActiveAccountId"] = val;
                    }
                }
            }

            if (fdsRes.Success && fdsRes.Data != null)
            {
                foreach (var fd in fdsRes.Data)
                {
                    if (fd.Status == "Active")
                    {
                        string text = $"FD-{fd.FDId} - Principal: \u20B9{fd.PrincipalAmount:N2} ({fd.InterestRate:N1}%)";
                        string val = "FD_" + fd.FDId;
                        ddlActiveAccount.Items.Add(new ListItem(text, val));
                    }
                }
            }

            if (!string.IsNullOrEmpty(currentActiveId) && ddlActiveAccount.Items.FindByValue(currentActiveId) != null)
            {
                ddlActiveAccount.SelectedValue = currentActiveId;
            }
        }

        public double GetTokenRemainingSeconds()
        {
            if (Session["Token"] == null) return 0;
            try
            {
                string token = Session["Token"].ToString();
                string[] parts = token.Split('.');
                if (parts.Length > 1)
                {
                    string payload = parts[1];
                    int padLength = 4 - (payload.Length % 4);
                    if (padLength < 4) payload += new string('=', padLength);

                    byte[] bytes = Convert.FromBase64String(payload);
                    string json = Encoding.UTF8.GetString(bytes);

                    var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                    if (dict != null && dict.ContainsKey("exp"))
                    {
                        long exp = Convert.ToInt64(dict["exp"]);
                        DateTime expTime = DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
                        double remaining = (expTime - DateTime.UtcNow).TotalSeconds;
                        return remaining > 0 ? remaining : 0;
                    }
                }
            }
            catch { }
            return 900; // default 15 mins
        }

        public string GetFormattedTokenRemainingTime()
        {
            double seconds = GetTokenRemainingSeconds();
            int minutes = (int)(seconds / 60);
            int secs = (int)(seconds % 60);
            return $"{minutes:D2}:{secs:D2}";
        }
    }
}