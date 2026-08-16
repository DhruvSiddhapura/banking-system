using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Layouts
{
    public partial class Customer : System.Web.UI.MasterPage
    {
        public bool IsFdActive
        {
            get
            {
                return Session["ActiveAccountId"] != null && Session["ActiveAccountId"].ToString().StartsWith("FD_");
            }
        }

        public bool IsApplicationPending { get; set; } = false;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Authorize Customer role
            if (Session["UserRole"] != null && Session["UserRole"].ToString() != "Customer")
            {
                // If an Admin tries to access Customer pages, redirect to Admin dashboard
                if (Session["UserRole"].ToString() == "Admin" || Session["UserRole"].ToString() == "Auditor")
                {
                    Response.Redirect("~/Pages/Admin/AdminDashboard.aspx");
                }
                else
                {
                    Response.Redirect("~/Pages/Auth/Login.aspx?error=unauthorized");
                }
            }

            // Block access to other pages if registration application is not yet approved
            if (Session["Token"] != null && Session["UserRole"]?.ToString() == "Customer" && Session["CustomerId"] != null)
            {
                try
                {
                    int customerId = Convert.ToInt32(Session["CustomerId"]);
                    string token = Session["Token"].ToString();

                    var appRes = ApiClient.GetAsync<Newtonsoft.Json.Linq.JObject>($"customers/{customerId}/application", token).GetAwaiter().GetResult();
                    if (appRes.Success && appRes.Data != null)
                    {
                        string overallStatus = appRes.Data["overallStatus"]?.ToString();
                        if (overallStatus != "Approved")
                        {
                            var accountsRes = ApiClient.GetAsync<System.Collections.Generic.List<AccountDto>>($"accounts/customer/{customerId}", token).GetAwaiter().GetResult();
                            bool hasActiveAccount = false;
                            if (accountsRes.Success && accountsRes.Data != null)
                            {
                                foreach (var acc in accountsRes.Data)
                                {
                                    if (acc.Status == "Active")
                                    {
                                        hasActiveAccount = true;
                                        break;
                                    }
                                }
                            }

                            if (!hasActiveAccount)
                            {
                                IsApplicationPending = true;

                                string path = Request.AppRelativeCurrentExecutionFilePath.ToLower();
                                if (!path.Contains("dashboard") && !path.Contains("profile"))
                                {
                                    Response.Redirect("~/Pages/Auth/Dashboard.aspx");
                                }
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Fallback to allow if API is offline or database is not migrated yet
                }
            }
        }
    }
}