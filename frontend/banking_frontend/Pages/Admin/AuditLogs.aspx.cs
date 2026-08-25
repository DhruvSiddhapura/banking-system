using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Newtonsoft.Json.Linq;
using banking_frontend.Helpers;

namespace banking_frontend.Admin
{
    public partial class AuditLogs : System.Web.UI.Page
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
                Session["AdminSelectedAuditId"] = null;
                txtStartDate.Text = "";
                txtEndDate.Text = "";
                txtSearchKey.Text = "";

                // Populate ddlModule
                ddlModule.Items.Clear();
                ddlModule.Items.Add(new ListItem("All Modules", "All"));
                ddlModule.Items.Add(new ListItem("Authentication", "Authentication"));
                ddlModule.Items.Add(new ListItem("Customer", "Customer"));
                ddlModule.Items.Add(new ListItem("Account", "Account"));
                ddlModule.Items.Add(new ListItem("Beneficiary", "Beneficiary"));
                ddlModule.Items.Add(new ListItem("Transaction", "Transaction"));
                ddlModule.Items.Add(new ListItem("Cards", "Cards"));
                ddlModule.Items.Add(new ListItem("Loans", "Loans"));
                ddlModule.Items.Add(new ListItem("Fixed Deposit", "Fixed Deposit"));
                ddlModule.Items.Add(new ListItem("Administration", "Administration"));

                // Populate ddlAction
                ddlAction.Items.Clear();
                ddlAction.Items.Add(new ListItem("All Actions", "All"));
                ddlAction.Items.Add(new ListItem("Login", "Login"));
                ddlAction.Items.Add(new ListItem("Logout", "Logout"));
                ddlAction.Items.Add(new ListItem("Deposit", "Deposit"));
                ddlAction.Items.Add(new ListItem("Withdraw", "Withdraw"));
                ddlAction.Items.Add(new ListItem("Transfer", "Transfer"));
                ddlAction.Items.Add(new ListItem("FreezeAccount", "FreezeAccount"));
                ddlAction.Items.Add(new ListItem("CloseAccount", "CloseAccount"));
                ddlAction.Items.Add(new ListItem("IssueCard", "IssueCard"));
                ddlAction.Items.Add(new ListItem("BlockCard", "BlockCard"));
                ddlAction.Items.Add(new ListItem("ApproveLoan", "ApproveLoan"));
                ddlAction.Items.Add(new ListItem("RejectLoan", "RejectLoan"));
                ddlAction.Items.Add(new ListItem("ActivateCustomer", "ActivateCustomer"));

                // Populate ddlPerformedBy
                ddlPerformedBy.Items.Clear();
                ddlPerformedBy.Items.Add(new ListItem("All Operators", "All"));
                ddlPerformedBy.Items.Add(new ListItem("Customer", "Customer"));
                ddlPerformedBy.Items.Add(new ListItem("Administrator", "Administrator"));
                ddlPerformedBy.Items.Add(new ListItem("System Core", "System"));

                // Populate ddlStatus
                ddlStatus.Items.Clear();
                ddlStatus.Items.Add(new ListItem("All Statuses", "All"));
                ddlStatus.Items.Add(new ListItem("Success Only", "Success"));
                ddlStatus.Items.Add(new ListItem("Failed Only", "Failed"));

                // Set default selected values
                ddlModule.SelectedValue = "All";
                ddlAction.SelectedValue = "All";
                ddlPerformedBy.SelectedValue = "All";
                ddlStatus.SelectedValue = "All";

                LoadStatsAndOverview();
                LoadAuditLogsList();
            }
        }

        private void LoadStatsAndOverview()
        {
            string token = Session["Token"].ToString();
            var response = ApiClient.GetAsync<JObject>("audit/stats", token).GetAwaiter().GetResult();

            if (response.Success && response.Data != null)
            {
                var data = response.Data;
                litScopeTotal.Text = data["totalRecords"] != null ? Convert.ToInt64(data["totalRecords"]).ToString("N0") : "0";
                litScopeToday.Text = data["todayLogs"] != null ? Convert.ToInt32(data["todayLogs"]).ToString("N0") : "0";

                litStatSuccessLogins.Text = data["successfulLogins"]?.ToString() ?? "0";
                litStatFailedLogins.Text = data["failedLogins"]?.ToString() ?? "0";
                litStatPassChanges.Text = data["passwordChanges"]?.ToString() ?? "0";
                litStatDeposits.Text = data["deposits"]?.ToString() ?? "0";
                litStatWithdrawals.Text = data["withdrawals"]?.ToString() ?? "0";
                litStatTransfers.Text = data["transfers"]?.ToString() ?? "0";
                litStatKYC.Text = data["kycApprovals"]?.ToString() ?? "0";
                litStatLoans.Text = data["loanApprovals"]?.ToString() ?? "0";
                litStatCards.Text = data["cardIssues"]?.ToString() ?? "0";
                litStatFreezes.Text = data["accountFreezes"]?.ToString() ?? "0";
                litStatLockedUsers.Text = data["lockedUsers"]?.ToString() ?? "0";
                litStatUnlockedUsers.Text = data["unlockedUsers"]?.ToString() ?? "0";
                litStatFrozenAccounts.Text = data["frozenAccounts"]?.ToString() ?? "0";
                litStatBlockedCards.Text = data["blockedCards"]?.ToString() ?? "0";
            }
        }

        private void LoadAuditLogsList()
        {
            string token = Session["Token"].ToString();
            string search = txtSearchKey.Text.Trim();
            string module = ddlModule.SelectedValue;
            string action = ddlAction.SelectedValue;
            string performedBy = ddlPerformedBy.SelectedValue;
            string status = ddlStatus.SelectedValue;

            string fromDateStr = txtStartDate.Text;
            string toDateStr = txtEndDate.Text;

            // Formulate query URL
            var urlBuilder = new StringBuilder("audit/logs?1=1");
            if (!string.IsNullOrEmpty(module)) urlBuilder.Append($"&module={HttpUtility.UrlEncode(module)}");
            if (!string.IsNullOrEmpty(fromDateStr)) urlBuilder.Append($"&fromDate={HttpUtility.UrlEncode(fromDateStr)}");
            if (!string.IsNullOrEmpty(toDateStr)) urlBuilder.Append($"&toDate={HttpUtility.UrlEncode(toDateStr)}");
            if (!string.IsNullOrEmpty(search)) urlBuilder.Append($"&search={HttpUtility.UrlEncode(search)}");
            if (!string.IsNullOrEmpty(action)) urlBuilder.Append($"&action={HttpUtility.UrlEncode(action)}");
            if (!string.IsNullOrEmpty(performedBy)) urlBuilder.Append($"&performedBy={HttpUtility.UrlEncode(performedBy)}");
            if (!string.IsNullOrEmpty(status)) urlBuilder.Append($"&status={HttpUtility.UrlEncode(status)}");

            var response = ApiClient.GetAsync<List<AuditLogDto>>(urlBuilder.ToString(), token).GetAwaiter().GetResult();
            var list = response.Data ?? new List<AuditLogDto>();

            rptAuditRecords.DataSource = list;
            rptAuditRecords.DataBind();

            phEmptyList.Visible = list.Count == 0;

            // Maintain details inspector state
            string selId = Session["AdminSelectedAuditId"]?.ToString();
            if (!string.IsNullOrEmpty(selId))
            {
                BindAuditDetails(selId, list);
            }
        }

        protected void Filters_Changed(object sender, EventArgs e)
        {
            Session["AdminSelectedAuditId"] = null;
            LoadAuditLogsList();
            phNoSelection.Visible = true;
            phSelectionDetails.Visible = false;
        }

        protected void rptAuditRecords_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectAudit")
            {
                string id = e.CommandArgument.ToString();
                Session["AdminSelectedAuditId"] = id;
                LoadAuditLogsList();
            }
        }

        private void BindAuditDetails(string id, List<AuditLogDto> list)
        {
            phNoSelection.Visible = false;
            phSelectionDetails.Visible = true;

            var logObj = list.FirstOrDefault(x => x.AuditLogId.ToString() == id);
            if (logObj != null)
            {
                litDetId.Text = logObj.AuditLogId.ToString();
                litDetTimestamp.Text = logObj.Timestamp.ToString("yyyy-MM-dd HH:mm:ss UTC");
                litDetModule.Text = logObj.Module;
                litDetAction.Text = logObj.Action;
                litDetStatus.Text = $"<span class='badge badge-{(logObj.Status.ToLower() == "success" ? "success" : "failed")}'>{logObj.Status}</span>";

                litDetUsername.Text = logObj.Username;
                litDetRole.Text = string.IsNullOrEmpty(logObj.RoleName) ? "System Core / Internal" : logObj.RoleName;
                litDetUserId.Text = logObj.UserId?.ToString() ?? "N/A (System Automated)";

                litDetEntityName.Text = string.IsNullOrEmpty(logObj.EntityName) ? "N/A" : logObj.EntityName;
                litDetEntityId.Text = string.IsNullOrEmpty(logObj.EntityId) ? "N/A" : logObj.EntityId.Replace("$", "\u20B9");

                litDetDetails.Text = string.IsNullOrEmpty(logObj.Details) ? "No description details provided." : logObj.Details.Replace("$", "\u20B9").Replace("â,¹", "\u20B9");

                // Extract IP address from details if formatted
                string ipAddress = "N/A";
                if (!string.IsNullOrEmpty(logObj.Details))
                {
                    int ipIndex = logObj.Details.IndexOf("IP:", StringComparison.OrdinalIgnoreCase);
                    if (ipIndex >= 0)
                    {
                        ipAddress = logObj.Details.Substring(ipIndex + 3).Split(' ')[0].Trim();
                    }
                }
                litDetIP.Text = ipAddress;
            }
        }

        protected string GetCategoryIcon(string module)
        {
            switch (module.ToLower())
            {
                case "authentication":
                    return "<i class='fa-solid fa-key' style='color:var(--accent-gold);'></i>";
                case "customer":
                    return "<i class='fa-solid fa-user' style='color:var(--accent-primary);'></i>";
                case "account":
                    return "<i class='fa-solid fa-vault' style='color:var(--accent-success);'></i>";
                case "beneficiary":
                    return "<i class='fa-solid fa-user-group' style='color:var(--accent-success);'></i>";
                case "transaction":
                    return "<i class='fa-solid fa-money-bill-transfer' style='color:var(--accent-success);'></i>";
                case "cards":
                    return "<i class='fa-solid fa-credit-card' style='color:var(--accent-primary);'></i>";
                case "loans":
                    return "<i class='fa-solid fa-hand-holding-dollar' style='color:var(--accent-warning);'></i>";
                case "fixed deposit":
                    return "<i class='fa-solid fa-piggy-bank' style='color:var(--accent-gold);'></i>";
                case "administration":
                    return "<i class='fa-solid fa-user-shield' style='color:var(--accent-primary);'></i>";
                default:
                    return "<i class='fa-solid fa-circle-nodes'></i>";
            }
        }

        protected string GetLogMetric(string details, string entityId)
        {
            if (string.IsNullOrEmpty(details))
            {
                return string.IsNullOrEmpty(entityId) ? "" : entityId.Replace("$", "\u20B9");
            }

            string cleanDetails = details.Replace("$", "\u20B9").Replace("â,¹", "\u20B9");

            int rupeeIndex = cleanDetails.IndexOf("\u20B9");
            if (rupeeIndex >= 0)
            {
                var amountPart = cleanDetails.Substring(rupeeIndex).Split(' ')[0];
                return amountPart;
            }

            if (!string.IsNullOrEmpty(entityId) && entityId.Length < 16)
            {
                return entityId.Replace("$", "\u20B9");
            }

            return "";
        }

        protected void btnExportCSV_Click(object sender, EventArgs e)
        {
            string token = Session["Token"].ToString();
            string search = txtSearchKey.Text.Trim();
            string module = ddlModule.SelectedValue;
            string action = ddlAction.SelectedValue;
            string performedBy = ddlPerformedBy.SelectedValue;
            string status = ddlStatus.SelectedValue;
            string fromDateStr = txtStartDate.Text;
            string toDateStr = txtEndDate.Text;

            var urlBuilder = new StringBuilder("audit/logs?1=1");
            if (!string.IsNullOrEmpty(module)) urlBuilder.Append($"&module={HttpUtility.UrlEncode(module)}");
            if (!string.IsNullOrEmpty(fromDateStr)) urlBuilder.Append($"&fromDate={HttpUtility.UrlEncode(fromDateStr)}");
            if (!string.IsNullOrEmpty(toDateStr)) urlBuilder.Append($"&toDate={HttpUtility.UrlEncode(toDateStr)}");
            if (!string.IsNullOrEmpty(search)) urlBuilder.Append($"&search={HttpUtility.UrlEncode(search)}");
            if (!string.IsNullOrEmpty(action)) urlBuilder.Append($"&action={HttpUtility.UrlEncode(action)}");
            if (!string.IsNullOrEmpty(performedBy)) urlBuilder.Append($"&performedBy={HttpUtility.UrlEncode(performedBy)}");
            if (!string.IsNullOrEmpty(status)) urlBuilder.Append($"&status={HttpUtility.UrlEncode(status)}");

            var response = ApiClient.GetAsync<List<AuditLogDto>>(urlBuilder.ToString(), token).GetAwaiter().GetResult();
            var list = response.Data ?? new List<AuditLogDto>();

            // Construct CSV string
            var csv = new StringBuilder();
            csv.AppendLine("AuditLogId,Timestamp,Module,Action,PerformedBy,Role,EntityName,EntityId,Status,Details");

            foreach (var log in list)
            {
                csv.AppendLine(string.Format("{0},\"{1:yyyy-MM-dd HH:mm:ss}\",\"{2}\",\"{3}\",\"{4}\",\"{5}\",\"{6}\",\"{7}\",\"{8}\",\"{9}\"",
                    log.AuditLogId,
                    log.Timestamp,
                    log.Module,
                    log.Action,
                    log.Username,
                    log.RoleName ?? "System",
                    log.EntityName ?? "",
                    log.EntityId ?? "",
                    log.Status,
                    log.Details?.Replace("\"", "\"\"") ?? ""
                ));
            }

            string filename = $"SystemAuditLogs_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            Response.Clear();
            Response.Buffer = true;
            Response.AddHeader("content-disposition", $"attachment;filename={filename}");
            Response.Charset = "";
            Response.ContentType = "application/text";
            Response.Output.Write(csv.ToString());
            Response.Flush();
            Response.End();
        }
    }

    public class AuditLogDto
    {
        public long AuditLogId { get; set; }
        public int? UserId { get; set; }
        public string Username { get; set; }
        public string Module { get; set; }
        public string Action { get; set; }
        public string EntityName { get; set; }
        public string EntityId { get; set; }
        public string Status { get; set; }
        public string Details { get; set; }
        public DateTime Timestamp { get; set; }
        public string RoleName { get; set; }
    }
}