<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="NotificationBell.ascx.cs" Inherits="banking_frontend.Controls.NotificationBell" %>

<div class="dropdown notification-container">
    <button type="button" class="notification-trigger" data-bs-toggle="dropdown" aria-expanded="false">
        <i class="fa-regular fa-bell"></i>
        <asp:Panel ID="pnlBadge" runat="server" CssClass="badge-dot" Visible="true"></asp:Panel>
    </button>
    <ul class="dropdown-menu dropdown-menu-end p-0 border-0 bg-transparent" style="width: 320px; z-index: 120;">
        <li>
            <div class="card shadow-lg overflow-hidden" style="border-radius: 12px; border: 1px solid var(--glass-border); background: var(--bg-secondary); color: var(--text-primary);">
                <div class="card-header d-flex justify-content-between align-items-center py-3" style="border-bottom: 1px solid var(--glass-border); background: var(--bg-tertiary);">
                    <span style="font-weight: 600; font-family: var(--font-heading); font-size: 0.95rem; color: var(--text-primary);">Notifications</span>
                    <div style="display: flex; gap: 8px; align-items: center;">
                        <asp:LinkButton ID="lnkMarkAllRead" runat="server" OnClick="lnkMarkAllRead_Click" style="text-decoration: none; font-size: 0.8rem; font-weight: bold; color: var(--accent-primary);">Mark all read</asp:LinkButton>
                        <span style="color: var(--glass-border); font-size: 0.8rem;">|</span>
                        <asp:LinkButton ID="lnkClearAll" runat="server" OnClick="lnkClearAll_Click" style="text-decoration: none; font-size: 0.8rem; font-weight: bold; color: var(--accent-danger);">Clear all</asp:LinkButton>
                    </div>
                </div>
                <div class="list-group list-group-flush bg-transparent" style="max-height: 240px; overflow-y: auto;">
                    <asp:Repeater ID="rptNotifications" runat="server" OnItemCommand="rptNotifications_ItemCommand">
                        <ItemTemplate>
                            <div class="list-group-item bg-transparent py-3 px-3 hover-item" style='border-bottom: 1px solid var(--glass-border); transition: background 0.2s; <%# Convert.ToBoolean(Eval("IsRead")) ? "" : "background: rgba(37, 99, 235, 0.03) !important;" %>'>
                                <div class="d-flex justify-content-between align-items-start mb-1">
                                    <h6 class="mb-0" style="font-size: 0.85rem; font-weight: 600; color: <%# Convert.ToBoolean(Eval("IsRead")) ? "var(--text-secondary)" : "var(--accent-primary)" %>;"><%# Eval("Title") %></h6>
                                    <small style="font-size: 0.75rem; color: var(--text-muted);"><%# Eval("TimeAgo") %></small>
                                </div>
                                <p class="mb-0" style="font-size: 0.8rem; line-height: 1.3; color: var(--text-secondary); margin-right: 20px;"><%# Eval("Message") %></p>
                                <asp:PlaceHolder ID="phUnreadActions" runat="server" Visible='<%# !Convert.ToBoolean(Eval("IsRead")) %>'>
                                    <div class="text-end mt-1">
                                        <asp:LinkButton ID="btnRead" runat="server" CommandName="MarkRead" CommandArgument='<%# Eval("NotificationId") %>' style="font-size:0.7rem; color:var(--text-muted); text-decoration:none;"><i class="fa-solid fa-check"></i> Mark read</asp:LinkButton>
                                    </div>
                                </asp:PlaceHolder>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:Panel ID="pnlNoNotifications" runat="server" CssClass="text-center py-4" Visible="false" style="font-size: 0.85rem; color: var(--text-muted);">
                        <i class="fa-regular fa-bell-slash d-block mb-2" style="font-size: 1.5rem;"></i> No new notifications
                    </asp:Panel>
                </div>
            </div>
        </li>
    </ul>
</div>

<style>
.hover-item:hover {
    background-color: var(--bg-tertiary) !important;
}
</style>

<script type="text/javascript">
    document.addEventListener("DOMContentLoaded", function () {
        var notifTrigger = document.querySelector('.notification-trigger');
        if (notifTrigger) {
            notifTrigger.addEventListener('click', function () {
                var token = '<%= Session["Token"] %>';
                if (!token) return;

                // Hide the badge immediately for instant feedback
                var badge = document.querySelector('.badge-dot');
                if (badge) {
                    badge.style.display = 'none';
                }

                // Call the API to mark all as read
                var apiBase = '<%= System.Configuration.ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "http://localhost:5193/api/" %>';
                fetch(apiBase + 'notifications/read-all', {
                    method: 'PUT',
                    headers: {
                        'Authorization': 'Bearer ' + token,
                        'Content-Type': 'application/json'
                    }
                }).then(function (response) {
                    if (response.ok) {
                        // Change styling of unread notifications inside the dropdown to "read" state
                        var titles = document.querySelectorAll('.notification-container h6');
                        titles.forEach(function (h6) {
                            h6.style.color = 'var(--text-secondary)';
                        });
                        var items = document.querySelectorAll('.notification-container .list-group-item');
                        items.forEach(function (item) {
                            item.style.setProperty('background', 'transparent', 'important');
                        });
                        var markReadButtons = document.querySelectorAll('.notification-container [id*="btnRead"]');
                        markReadButtons.forEach(function (btn) {
                            btn.style.display = 'none';
                        });
                    }
                }).catch(function (err) {
                    console.error("Failed to mark notifications as read:", err);
                });
            });
        }
    });
</script>
