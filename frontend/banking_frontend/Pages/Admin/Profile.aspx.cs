using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;
using banking_frontend.Helpers;

namespace banking_frontend.Admin
{
    public partial class AdminProfile : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // 1. Guard against non-admin and unauthenticated sessions
            if (Session["Token"] == null)
            {
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            string userRole = Session["UserRole"]?.ToString();
            if (userRole != "Admin")
            {
                Session.Clear();
                Response.Redirect("~/Pages/Auth/Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                pnlSuccess.Visible = false;
                pnlError.Visible = false;
                LoadAdminProfile();
            }
        }

        private void LoadAdminProfile()
        {
            string token = Session["Token"].ToString();
            var response = ApiClient.GetAsync<JObject>("profiles/me", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                var data = response.Data;

                string firstName = data["firstName"]?.ToString();
                string lastName = data["lastName"]?.ToString();
                string username = data["username"]?.ToString() ?? "Admin";

                if (string.IsNullOrEmpty(firstName)) firstName = "Admin";
                if (string.IsNullOrEmpty(lastName)) lastName = "User";

                string fullName = $"{firstName} {lastName}";
                litHeroName.Text = fullName;
                litHeroId.Text = data["userId"]?.ToString() ?? "0";
                litHeroUsername.Text = username;
                litHeroRole.Text = data["roleName"]?.ToString() ?? "Administrator";
                litHeroEmail.Text = data["contactEmail"]?.ToString() ?? data["primaryEmail"]?.ToString() ?? "N/A";
                litHeroPhone.Text = data["contactPhone"]?.ToString() ?? "N/A";

                DateTime? lastLogin = data["lastLoginAt"] != null ? (DateTime?)data["lastLoginAt"].ToObject<DateTime>() : null;
                litHeroLastLogin.Text = lastLogin.HasValue ? lastLogin.Value.ToString("yyyy-MM-dd HH:mm") : "First Session";

                // Avatar Photo
                string photoUrl = data["profilePictureUrl"]?.ToString();
                if (!string.IsNullOrEmpty(photoUrl))
                {
                    imgAvatar.ImageUrl = photoUrl;
                    imgAvatar.Visible = true;
                    iAvatarPlaceholder.Visible = false;
                    txtAvatarUrl.Text = photoUrl;
                }
                else
                {
                    imgAvatar.Visible = false;
                    iAvatarPlaceholder.Visible = true;
                    txtAvatarUrl.Text = "";
                }

                // Summary Stats
                litSumRole.Text = data["roleName"]?.ToString() ?? "Admin";
                litSumStatus.Text = (data["isActive"] != null && (bool)data["isActive"]) ? "Active" : "Suspended";

                DateTime? joinedDate = data["createdAt"] != null ? (DateTime?)data["createdAt"].ToObject<DateTime>() : null;
                litSumJoined.Text = joinedDate.HasValue ? joinedDate.Value.ToString("yyyy-MM-dd") : "N/A";

                litSumPassAge.Text = "Standard";
                litSumLocked.Text = (data["isLocked"] != null && (bool)data["isLocked"]) ? "LOCKED" : "UNLOCKED";
                litSumFailedAttempts.Text = data["failedLoginCount"]?.ToString() ?? "0";

                // Personal Info Read-only View
                litViewFirstName.Text = firstName;
                litViewLastName.Text = lastName;
                litViewEmail.Text = data["contactEmail"]?.ToString() ?? data["primaryEmail"]?.ToString() ?? "N/A";
                litViewPhone.Text = data["contactPhone"]?.ToString() ?? "N/A";

                // Personal Info Editor Fields
                txtFirstName.Text = firstName;
                txtLastName.Text = lastName;
                txtEmail.Text = data["contactEmail"]?.ToString() ?? data["primaryEmail"]?.ToString();
                txtPhone.Text = data["contactPhone"]?.ToString();

                // If this is a system admin without a Customer link, disable First/Last Name inputs
                bool hasCustomer = data["customerId"] != null && data["customerId"].Type != JTokenType.Null;
                if (!hasCustomer)
                {
                    txtFirstName.Enabled = false;
                    txtLastName.Enabled = false;
                    txtFirstName.ToolTip = "System accounts cannot rename first/last parameters.";
                    txtLastName.ToolTip = "System accounts cannot rename first/last parameters.";
                }



                // Activity logs
                litActCurrentLogin.Text = Session["LoginTime"] != null ? Convert.ToDateTime(Session["LoginTime"]).ToString("yyyy-MM-dd HH:mm UTC") : DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC");
                litActLastLogin.Text = lastLogin.HasValue ? lastLogin.Value.ToString("yyyy-MM-dd HH:mm") : "N/A";
                litActLastPassChange.Text = "No Password Reset Logs";
            }
        }

        protected void btnToggleEdit_Click(object sender, EventArgs e)
        {
            phPersonalReadOnly.Visible = false;
            phPersonalEdit.Visible = true;
        }

        protected void btnCancelPersonal_Click(object sender, EventArgs e)
        {
            phPersonalReadOnly.Visible = true;
            phPersonalEdit.Visible = false;
        }

        protected void btnSavePersonal_Click(object sender, EventArgs e)
        {
            Page.Validate("AdminProfileGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string token = Session["Token"].ToString();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string rawTheme = hfTheme.Value;
            if (string.IsNullOrEmpty(rawTheme)) rawTheme = "dark";
            string theme = char.ToUpper(rawTheme[0]) + rawTheme.Substring(1).ToLower();
            string first = txtFirstName.Text.Trim();
            string last = txtLastName.Text.Trim();

            var req = new
            {
                ContactEmail = email,
                ContactPhone = phone,
                Theme = theme,
                FirstName = txtFirstName.Enabled ? first : null,
                LastName = txtLastName.Enabled ? last : null
            };

            var response = ApiClient.PutAsync<object, object>("profiles/me", req, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Personal information updated successfully.";
                phPersonalReadOnly.Visible = true;
                phPersonalEdit.Visible = false;
                LoadAdminProfile();
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to update profile details.";
            }
        }

        protected void btnSaveAvatar_Click(object sender, EventArgs e)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string token = Session["Token"].ToString();
            string photoUrl = txtAvatarUrl.Text.Trim();

            if (string.IsNullOrEmpty(photoUrl))
            {
                pnlError.Visible = true;
                litErrorMsg.Text = "Please provide a valid image file URL.";
                return;
            }

            var response = ApiClient.PostAsync<object, object>("profiles/me/photo", new { PhotoUrl = photoUrl }, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Profile picture updated successfully.";
                LoadAdminProfile();
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to update profile picture.";
            }
        }

        protected void btnChangePassword_Click(object sender, EventArgs e)
        {
            Page.Validate("AdminPasswordGroup");
            if (!Page.IsValid) return;

            pnlSuccess.Visible = false;
            pnlError.Visible = false;

            string oldPass = txtCurrentPassword.Text;
            string newPass = txtNewPassword.Text;
            string confPass = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confPass))
            {
                pnlError.Visible = true;
                litErrorMsg.Text = "All password fields are required.";
                return;
            }

            if (newPass != confPass)
            {
                pnlError.Visible = true;
                litErrorMsg.Text = "New password and confirmation fields do not match.";
                return;
            }

            if (newPass.Length < 8)
            {
                pnlError.Visible = true;
                litErrorMsg.Text = "New password must be at least 8 characters long.";
                return;
            }

            string token = Session["Token"].ToString();
            var response = ApiClient.PostAsync<object, object>("auth/change-password", new { OldPassword = oldPass, NewPassword = newPass }, token).GetAwaiter().GetResult();

            if (response.Success)
            {
                pnlSuccess.Visible = true;
                litSuccessMsg.Text = "Password changed successfully.";
                txtCurrentPassword.Text = "";
                txtNewPassword.Text = "";
                txtConfirmPassword.Text = "";
            }
            else
            {
                pnlError.Visible = true;
                litErrorMsg.Text = response.Message ?? "Failed to change password. Please verify current credentials.";
            }
        }

        // Client-side theme button callback executes javascript locally
    }
}
