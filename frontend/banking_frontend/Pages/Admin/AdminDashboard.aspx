<%@ Page Title="Admin Dashboard" Language="C#" MasterPageFile="~/Layouts/Admin.master" AutoEventWireup="true" CodeBehind="AdminDashboard.aspx.cs" Inherits="banking_frontend.Admin.AdminDashboard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Admin/AdminDashboard.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="AdminContent" runat="server">
    <div class="admin-dashboard-container">
        
        <!-- 1. Greeting & Administrator Information -->
        <div class="admin-greeting-card">
            <div class="admin-greeting-left">
                <div class="admin-avatar">SA</div>
                <div>
                    <h1 style="font-size: 1.5rem; color: var(--text-primary); margin: 0;">Good Morning, Administrator</h1>
                    <span class="admin-title-label">Senior Administrator</span>
                </div>
            </div>
            <div class="admin-session-details">
                <div class="session-stat-box">
                    <span class="session-stat-label">Last Login</span>
                    <span class="session-stat-value"><asp:Literal ID="litLastLogin" runat="server">22 Jul 2026 23:45</asp:Literal></span>
                </div>
                <div class="session-stat-box">
                    <span class="session-stat-label">Current Login</span>
                    <span class="session-stat-value"><asp:Literal ID="litCurrentLogin" runat="server">23 Jul 2026 12:00</asp:Literal></span>
                </div>
                <div class="session-stat-box">
                    <span class="session-stat-label">Session Timer</span>
                    <span class="session-stat-value" id="lblSessionDuration">00:00:00</span>
                </div>
            </div>
        </div>

        <!-- 2. Today's Overview -->
        <div class="today-overview-grid">
            <div class="overview-tile">
                <div class="overview-title">Customers <i class="fa-solid fa-users" style="color:var(--accent-primary);"></i></div>
                <div class="overview-value"><asp:Literal ID="litTotalCustomers" runat="server">0</asp:Literal></div>
                <div class="overview-change-badge badge-positive" id="boxCustChange" runat="server">
                    <i class="fa-solid fa-arrow-trend-up"></i> +<asp:Literal ID="litTodayCustomers" runat="server">0</asp:Literal> Today
                </div>
            </div>
            <div class="overview-tile">
                <div class="overview-title">Accounts <i class="fa-solid fa-wallet" style="color:var(--accent-success);"></i></div>
                <div class="overview-value"><asp:Literal ID="litTotalAccounts" runat="server">0</asp:Literal></div>
                <div class="overview-change-badge badge-positive" id="boxAccChange" runat="server">
                    <i class="fa-solid fa-arrow-trend-up"></i> +<asp:Literal ID="litTodayAccounts" runat="server">0</asp:Literal> Today
                </div>
            </div>
            <div class="overview-tile">
                <div class="overview-title">Cards <i class="fa-solid fa-credit-card" style="color:var(--accent-warning);"></i></div>
                <div class="overview-value"><asp:Literal ID="litTotalCards" runat="server">0</asp:Literal></div>
                <div class="overview-change-badge badge-positive" id="boxCardChange" runat="server">
                    <i class="fa-solid fa-arrow-trend-up"></i> +<asp:Literal ID="litTodayCards" runat="server">0</asp:Literal> Today
                </div>
            </div>
            <div class="overview-tile">
                <div class="overview-title">Loans <i class="fa-solid fa-file-invoice-dollar" style="color:#a855f7;"></i></div>
                <div class="overview-value"><asp:Literal ID="litTotalLoansCount" runat="server">0</asp:Literal></div>
                <div class="overview-change-badge badge-positive" id="boxLoanChange" runat="server">
                    <i class="fa-solid fa-arrow-trend-up"></i> +<asp:Literal ID="litTodayLoans" runat="server">0</asp:Literal> Today
                </div>
            </div>
            <div class="overview-tile">
                <div class="overview-title">Fixed Deposits <i class="fa-solid fa-piggy-bank" style="color:#06b6d4;"></i></div>
                <div class="overview-value"><asp:Literal ID="litTotalFDs" runat="server">0</asp:Literal></div>
                <div class="overview-change-badge badge-positive" id="boxFdChange" runat="server">
                    <i class="fa-solid fa-arrow-trend-up"></i> +<asp:Literal ID="litTodayFDs" runat="server">0</asp:Literal> Today
                </div>
            </div>
            <div class="overview-tile">
                <div class="overview-title">Today's Volume <i class="fa-solid fa-money-bill-transfer" style="color:#ec4899;"></i></div>
                <div class="overview-value" style="font-size: 1.45rem; line-height: 2.2rem;"><asp:Literal ID="litTodayVolume" runat="server">&#8377;0.00</asp:Literal></div>
                <div class="overview-change-badge badge-neutral" style="font-size: 0.75rem; padding: 4px 8px;">
                    <asp:Literal ID="litTodayTxCount" runat="server">0</asp:Literal> success settled
                </div>
            </div>
        </div>

        <!-- 4 & 5. Split Business Summary and System Status Layout -->
        <div class="summary-status-split" style="margin-bottom: 2rem;">
            <!-- Business Summary -->
            <div class="summary-box">
                <h2 class="section-title" style="margin-bottom: 0;"><i class="fa-solid fa-briefcase" style="color:var(--accent-primary);"></i> Business Summary</h2>
                <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                <div class="business-summary-grid">
                    <div class="business-metric">
                        <span class="business-metric-label">Total Deposits</span>
                        <span class="business-metric-value" style="color:var(--accent-success);"><asp:Literal ID="litBusDeposits" runat="server">&#8377;0.00</asp:Literal></span>
                    </div>
                    <div class="business-metric">
                        <span class="business-metric-label">Total Loan Portfolio</span>
                        <span class="business-metric-value" style="color:#a855f7;"><asp:Literal ID="litBusLoans" runat="server">&#8377;0.00</asp:Literal></span>
                    </div>
                    <div class="business-metric">
                        <span class="business-metric-label">Total Fixed Deposits</span>
                        <span class="business-metric-value" style="color:#06b6d4;"><asp:Literal ID="litBusFDs" runat="server">&#8377;0.00</asp:Literal></span>
                    </div>
                    <div class="business-metric">
                        <span class="business-metric-label">Active Card Assets</span>
                        <span class="business-metric-value"><asp:Literal ID="litBusCards" runat="server">0</asp:Literal> Cards</span>
                    </div>
                    <div class="business-metric">
                        <span class="business-metric-label">Active Accounts</span>
                        <span class="business-metric-value"><asp:Literal ID="litBusAccounts" runat="server">0</asp:Literal> Accounts</span>
                    </div>
                </div>
            </div>

            <!-- System Status -->
            <div class="system-status-box">
                <h2 class="section-title" style="margin-bottom: 0;"><i class="fa-solid fa-shield-halved" style="color:var(--accent-primary);"></i> System Status</h2>
                <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                <div class="status-indicators-list">
                    <div class="status-row-indicator">
                        <span class="status-indicator-label"><i class="fa-solid fa-user-lock" style="color:var(--accent-danger);"></i> Locked Users</span>
                        <span class='<%= Convert.ToInt32(litLockedUsers.Text) > 0 ? "status-indicator-value alert-active" : "status-indicator-value" %>'>
                            <asp:Literal ID="litLockedUsers" runat="server">0</asp:Literal>
                        </span>
                    </div>
                    <div class="status-row-indicator">
                        <span class="status-indicator-label"><i class="fa-solid fa-snowflake" style="color:var(--accent-warning);"></i> Frozen Accounts</span>
                        <span class='<%= Convert.ToInt32(litFrozenAccounts.Text) > 0 ? "status-indicator-value alert-active" : "status-indicator-value" %>'>
                            <asp:Literal ID="litFrozenAccounts" runat="server">0</asp:Literal>
                        </span>
                    </div>
                    <div class="status-row-indicator">
                        <span class="status-indicator-label"><i class="fa-solid fa-user-slash" style="color:var(--text-secondary);"></i> Inactive Customers</span>
                        <span class="status-indicator-value"><asp:Literal ID="litInactiveCustomers" runat="server">0</asp:Literal></span>
                    </div>
                    <div class="status-row-indicator">
                        <span class="status-indicator-label"><i class="fa-solid fa-triangle-exclamation" style="color:var(--accent-danger);"></i> Failed Logins Today</span>
                        <span class='<%= Convert.ToInt32(litFailedLogins.Text) > 0 ? "status-indicator-value alert-active" : "status-indicator-value" %>'>
                            <asp:Literal ID="litFailedLogins" runat="server">0</asp:Literal>
                        </span>
                    </div>
                    <div class="status-row-indicator">
                        <span class="status-indicator-label"><i class="fa-solid fa-bell" style="color:var(--accent-primary);"></i> Unread Notifications</span>
                        <span class="status-indicator-value"><asp:Literal ID="litSystemNotifs" runat="server">0</asp:Literal></span>
                    </div>
                </div>
            </div>
        </div>

        <!-- 3. Pending Action Center -->
        <div class="pending-action-section" style="margin-bottom: 2rem;">
            <div class="section-header-row">
                <h2 class="section-title" style="margin-bottom: 0;"><i class="fa-solid fa-triangle-exclamation" style="color:var(--accent-primary);"></i> Pending Action Center</h2>
            </div>
            <p class="section-subtitle">System-wide requests awaiting immediate Senior Administrator review, compliance check, and authorization.</p>
            <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0.25rem 1.5rem; border-radius: 2px;" />

            <div class="pending-action-grid">
                <!-- KYC -->
                <div class="action-card urgent">
                    <div class="action-card-header">
                        <span class="action-card-title">Pending KYC Verification</span>
                        <span class='<%= Convert.ToInt32(litCountKYC.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountKYC" runat="server">0</asp:Literal> Waiting
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Verify customer identities and compliance documents to unlock account creations.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">View KYC Queue &rarr;</a>
                    </div>
                </div>

                <!-- Loan Requests -->
                <div class="action-card urgent">
                    <div class="action-card-header">
                        <span class="action-card-title">Pending Loan Requests</span>
                        <span class='<%= Convert.ToInt32(litCountLoans.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountLoans" runat="server">0</asp:Literal> Waiting
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Assess loan application details and approve, reject, or disburse funds.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Review Loans &rarr;</a>
                    </div>
                </div>

                <!-- Card Requests -->
                <div class="action-card">
                    <div class="action-card-header">
                        <span class="action-card-title">New Card Provisioning</span>
                        <span class='<%= Convert.ToInt32(litCountCardRequests.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountCardRequests" runat="server">0</asp:Literal> Waiting
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Review pending debit/virtual card requests linked to checking portfolios.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Manage Cards &rarr;</a>
                    </div>
                </div>

                <!-- Card Replacement -->
                <div class="action-card">
                    <div class="action-card-header">
                        <span class="action-card-title">Card Replacements</span>
                        <span class='<%= Convert.ToInt32(litCountCardReplacements.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountCardReplacements" runat="server">0</asp:Literal> Requests
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Process replacement triggers for lost or defective physical card items.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Process Replacements &rarr;</a>
                    </div>
                </div>

                <!-- Card Unblock -->
                <div class="action-card">
                    <div class="action-card-header">
                        <span class="action-card-title">Card Unblock Requests</span>
                        <span class='<%= Convert.ToInt32(litCountCardUnblocks.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountCardUnblocks" runat="server">0</asp:Literal> Requests
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Authorize activation overrides on security-blocked transaction card locks.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Release Blocks &rarr;</a>
                    </div>
                </div>

                <!-- Account Unfreeze -->
                <div class="action-card">
                    <div class="action-card-header">
                        <span class="action-card-title">Account Unfreeze Requests</span>
                        <span class='<%= Convert.ToInt32(litCountUnfreezes.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountUnfreezes" runat="server">0</asp:Literal> Requests
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Review administrative holds and verify clearance requirements to restore access.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Review Accounts &rarr;</a>
                    </div>
                </div>

                <!-- Account Closure -->
                <div class="action-card">
                    <div class="action-card-header">
                        <span class="action-card-title">Account Closures</span>
                        <span class='<%= Convert.ToInt32(litCountClosures.Text) > 0 ? "action-count-pill" : "action-count-pill zero" %>'>
                            <asp:Literal ID="litCountClosures" runat="server">0</asp:Literal> Requests
                        </span>
                    </div>
                    <p style="font-size: 0.8rem; color: var(--text-secondary); margin: 0.5rem 0;">Finalize account closures. Ensures balance is zero and clears liability records.</p>
                    <div class="action-card-footer">
                        <a href="<%= ResolveUrl("~/Pages/Admin/CustomerRequests.aspx") %>" class="btn-action-shortcut">Finalize Closures &rarr;</a>
                    </div>
                </div>
            </div>
        </div>

        <!-- 6. Recent Critical Activity -->
        <div class="activity-section">
            <h2 class="section-title" style="margin-bottom: 0;"><i class="fa-solid fa-clock-rotate-left" style="color:var(--accent-primary);"></i> Recent Critical Activity</h2>
            <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
            <p class="section-subtitle" style="margin-bottom:1.5rem;">Audit log feed of the latest 10 sensitive administrative and compliance events processed across the system.</p>

            <div class="activity-table-container">
                <asp:Repeater ID="rptCriticalActivity" runat="server">
                    <HeaderTemplate>
                        <table class="activity-table">
                            <thead>
                                <tr>
                                    <th>Timestamp (UTC)</th>
                                    <th>Operator / User</th>
                                    <th>Module</th>
                                    <th>Operation</th>
                                    <th>Status</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td style="color: var(--text-secondary); font-family: monospace;"><%# Eval("Timestamp", "{0:yyyy-MM-dd HH:mm:ss}") %></td>
                            <td style="font-weight:600;"><%# Eval("Actor") %></td>
                            <td><%# Eval("Module") %></td>
                            <td><%# Eval("Action") %></td>
                            <td>
                                <span class='<%# Eval("Status").ToString() == "Success" ? "activity-badge act-success" : "activity-badge act-failure" %>'>
                                    <%# Eval("Status") %>
                                </span>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
                <asp:PlaceHolder ID="phEmptyActivity" runat="server" Visible="false">
                    <div style="text-align: center; color: var(--text-secondary); padding: 3rem 0; font-size: 0.9rem;">
                        <i class="fa-solid fa-clock-rotate-left" style="font-size: 2.2rem; color: var(--text-muted); display: block; margin-bottom: 0.75rem;"></i>
                        <span>No recent critical activity found.</span>
                    </div>
                </asp:PlaceHolder>
            </div>
        </div>

        <!-- 7. Quick Actions -->
        <div class="quick-actions-section">
            <h2 class="section-title" style="margin-bottom: 0;"><i class="fa-solid fa-bolt" style="color:var(--accent-primary);"></i> Quick Admin Actions</h2>
            <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
            <div class="quick-actions-grid">
                <a href="<%= ResolveUrl("~/Pages/Admin/ManageCustomers.aspx") %>" class="btn-shortcut-card">
                    <i class="fa-solid fa-user-check"></i>
                    <span>Verify KYC Profiles</span>
                </a>
                <a href="<%= ResolveUrl("~/Pages/Admin/ManageAccounts.aspx") %>" class="btn-shortcut-card">
                    <i class="fa-solid fa-users-gear"></i>
                    <span>Manage Accounts</span>
                </a>
                <a href="<%= ResolveUrl("~/Pages/Admin/ManageAccounts.aspx") %>" class="btn-shortcut-card">
                    <i class="fa-solid fa-credit-card"></i>
                    <span>Manage Cards</span>
                </a>
                <a href="<%= ResolveUrl("~/Pages/Admin/ManageLoans.aspx") %>" class="btn-shortcut-card">
                    <i class="fa-solid fa-file-invoice-dollar"></i>
                    <span>Approve Loans</span>
                </a>
                <a href="<%= ResolveUrl("~/Pages/Admin/AuditLogs.aspx") %>" class="btn-shortcut-card">
                    <i class="fa-solid fa-clock-rotate-left"></i>
                    <span>View Audit Logs</span>
                </a>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="AdminScripts" runat="server">
    <script type="text/javascript">
        // Client-side Session Duration ticking timer
        document.addEventListener("DOMContentLoaded", function () {
            var loginTimeStr = '<%= Session["LoginTime"] ?? DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ssZ") %>';
            var startTime = new Date(loginTimeStr);
            if (isNaN(startTime.getTime())) {
                startTime = new Date();
            }

            function updateSessionTimer() {
                var now = new Date();
                var diff = Math.max(0, now - startTime); // difference in milliseconds
                
                var secs = Math.floor(diff / 1000);
                var mins = Math.floor(secs / 60);
                var hrs = Math.floor(mins / 60);
                
                secs = secs % 60;
                mins = mins % 60;
                
                var format = 
                    (hrs < 10 ? "0" + hrs : hrs) + ":" + 
                    (mins < 10 ? "0" + mins : mins) + ":" + 
                    (secs < 10 ? "0" + secs : secs);
                
                var element = document.getElementById("lblSessionDuration");
                if (element) {
                    element.innerText = format;
                }
            }

            setInterval(updateSessionTimer, 1000);
            updateSessionTimer();
        });
    </script>
</asp:Content>
