using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using banking_frontend.Helpers;

namespace banking_frontend.Controls
{
    public partial class NotificationBell : System.Web.UI.UserControl
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadNotifications();
            }
        }

        private void LoadNotifications()
        {
            if (Session["Token"] == null)
            {
                pnlBadge.Visible = false;
                pnlNoNotifications.Visible = true;
                rptNotifications.DataSource = null;
                rptNotifications.DataBind();
                return;
            }

            string token = Session["Token"].ToString();
            var res = ApiClient.GetAsync<List<NotificationDto>>("notifications", token).GetAwaiter().GetResult();
            
            if (res.Success && res.Data != null)
            {
                var unreadCount = res.Data.Count(n => !n.IsRead);
                pnlBadge.Visible = unreadCount > 0;

                var displayList = res.Data.Select(n => new NotificationDisplayItem
                {
                    NotificationId = n.NotificationId,
                    Title = n.NotificationType + " Alert",
                    Message = n.Message,
                    IsRead = n.IsRead,
                    TimeAgo = GetTimeAgo(n.CreatedAt)
                }).ToList();

                rptNotifications.DataSource = displayList;
                rptNotifications.DataBind();

                pnlNoNotifications.Visible = displayList.Count == 0;
            }
            else
            {
                pnlBadge.Visible = false;
                pnlNoNotifications.Visible = true;
                rptNotifications.DataSource = null;
                rptNotifications.DataBind();
            }
        }

        private string GetTimeAgo(DateTime dt)
        {
            var span = DateTime.UtcNow - dt;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
            return dt.ToString("MMM dd");
        }

        protected void lnkMarkAllRead_Click(object sender, EventArgs e)
        {
            if (Session["Token"] == null) return;
            string token = Session["Token"].ToString();

            var res = ApiClient.GetAsync<List<NotificationDto>>("notifications", token).GetAwaiter().GetResult();
            if (res.Success && res.Data != null)
            {
                var unread = res.Data.Where(n => !n.IsRead).ToList();
                foreach (var n in unread)
                {
                    ApiClient.PutAsync<object, object>($"notifications/{n.NotificationId}/read", null, token).GetAwaiter().GetResult();
                }
            }

            LoadNotifications();
        }

        protected void lnkClearAll_Click(object sender, EventArgs e)
        {
            if (Session["Token"] == null) return;
            string token = Session["Token"].ToString();

            ApiClient.DeleteAsync<object>("notifications", token).GetAwaiter().GetResult();
            LoadNotifications();
        }

        protected void rptNotifications_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "MarkRead")
            {
                if (Session["Token"] == null) return;
                string token = Session["Token"].ToString();
                long notifId = Convert.ToInt64(e.CommandArgument);

                ApiClient.PutAsync<object, object>($"notifications/{notifId}/read", null, token).GetAwaiter().GetResult();
                LoadNotifications();
            }
        }
    }

    [Serializable]
    public class NotificationDto
    {
        public long NotificationId { get; set; }
        public string NotificationType { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    [Serializable]
    public class NotificationDisplayItem
    {
        public long NotificationId { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public string TimeAgo { get; set; }
    }
}