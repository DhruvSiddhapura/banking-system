using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace banking_frontend.Layouts
{
    public partial class Admin : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Authorize Admin & Auditor roles
            if (Session["UserRole"] != null)
            {
                string userRole = Session["UserRole"].ToString();
                if (userRole != "Admin" && userRole != "Auditor")
                {
                    // Redirect non-administrative roles back to Customer dashboard
                    Response.Redirect("~/Pages/Auth/Dashboard.aspx");
                }
            }
            else
            {
                Response.Redirect("~/Pages/Auth/Login.aspx?error=unauthorized");
            }
        }
    }
}