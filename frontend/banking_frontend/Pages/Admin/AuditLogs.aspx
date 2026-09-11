<%@ Page Title="Audit & Monitoring" Language="C#" MasterPageFile="~/Layouts/Admin.master" AutoEventWireup="true" CodeBehind="AuditLogs.aspx.cs" Inherits="banking_frontend.Admin.AuditLogs" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Admin/AuditLogs.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="AdminContent" runat="server">
    <div class="audit-container">

        <!-- 1. Page Header -->
        <div class="workspace-header">
            <div class="header-title-box">
                <h1>Audit & Monitoring Logs</h1>
                <p>System History Logs | <asp:Literal ID="litScopeTotal" runat="server">0</asp:Literal> Records Registered | <asp:Literal ID="litScopeToday" runat="server">0</asp:Literal> Today</p>
            </div>
            
            <div class="export-btn-container">
                <asp:LinkButton ID="btnExportCSV" runat="server" CssClass="btn-action btn-action-secondary" OnClick="btnExportCSV_Click">
                    <i class="fa-solid fa-file-csv"></i> Export Current Results (CSV)
                </asp:LinkButton>
            </div>
        </div>

        <!-- 2. Audit Overview Summary Row -->
        <div class="overview-stats-grid">
            
            <!-- User Activity -->
            <div class="category-stats-card">
                <div class="category-stats-title"><i class="fa-solid fa-users"></i> User Activity</div>
                <hr style="border: none; border-top: 4px solid rgba(37, 99, 235, 0.25); margin: 0.6rem 0; border-radius: 2px;" />
                <div class="stats-list">
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-user-check" style="color:var(--accent-success); margin-right:4px;"></i> Successful Logins</span><span class="stats-value" style="color:var(--accent-success);"><asp:Literal ID="litStatSuccessLogins" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-user-xmark" style="color:var(--accent-danger); margin-right:4px;"></i> Failed Logins</span><span class="stats-value" style="color:var(--accent-danger);"><asp:Literal ID="litStatFailedLogins" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-key" style="margin-right:4px;"></i> Password Changes</span><span class="stats-value"><asp:Literal ID="litStatPassChanges" runat="server">0</asp:Literal></span></div>
                </div>
            </div>

            <!-- Banking Activity -->
            <div class="category-stats-card">
                <div class="category-stats-title"><i class="fa-solid fa-building-columns"></i> Banking Activity</div>
                <hr style="border: none; border-top: 4px solid rgba(37, 99, 235, 0.25); margin: 0.6rem 0; border-radius: 2px;" />
                <div class="stats-list">
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-arrow-down-to-bracket" style="margin-right:4px;"></i> Deposit Counter</span><span class="stats-value"><asp:Literal ID="litStatDeposits" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-arrow-up-from-bracket" style="margin-right:4px;"></i> Withdrawals</span><span class="stats-value"><asp:Literal ID="litStatWithdrawals" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-right-left" style="color:var(--accent-success); margin-right:4px;"></i> Transfers</span><span class="stats-value" style="color:var(--accent-success);"><asp:Literal ID="litStatTransfers" runat="server">0</asp:Literal></span></div>
                </div>
            </div>

            <!-- Administrative Activity -->
            <div class="category-stats-card">
                <div class="category-stats-title"><i class="fa-solid fa-user-shield"></i> Administration</div>
                <hr style="border: none; border-top: 4px solid rgba(37, 99, 235, 0.25); margin: 0.6rem 0; border-radius: 2px;" />
                <div class="stats-list">
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-id-card" style="margin-right:4px;"></i> KYC Approvals</span><span class="stats-value"><asp:Literal ID="litStatKYC" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-file-invoice-dollar" style="margin-right:4px;"></i> Loan Approvals</span><span class="stats-value"><asp:Literal ID="litStatLoans" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-credit-card" style="margin-right:4px;"></i> Card Issues</span><span class="stats-value"><asp:Literal ID="litStatCards" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-snowflake" style="color:var(--accent-warning); margin-right:4px;"></i> Account Freezes</span><span class="stats-value" style="color:var(--accent-warning);"><asp:Literal ID="litStatFreezes" runat="server">0</asp:Literal></span></div>
                </div>
            </div>

            <!-- Security Activity -->
            <div class="category-stats-card">
                <div class="category-stats-title"><i class="fa-solid fa-shield-halved"></i> Security & Locks</div>
                <hr style="border: none; border-top: 4px solid rgba(37, 99, 235, 0.25); margin: 0.6rem 0; border-radius: 2px;" />
                <div class="stats-list">
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-user-lock" style="color:var(--accent-danger); margin-right:4px;"></i> Locked Users</span><span class="stats-value" style="color:var(--accent-danger);"><asp:Literal ID="litStatLockedUsers" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-lock-open" style="color:var(--accent-success); margin-right:4px;"></i> Unlocked Users</span><span class="stats-value" style="color:var(--accent-success);"><asp:Literal ID="litStatUnlockedUsers" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-snowflake" style="color:var(--accent-warning); margin-right:4px;"></i> Frozen Accounts</span><span class="stats-value" style="color:var(--accent-warning);"><asp:Literal ID="litStatFrozenAccounts" runat="server">0</asp:Literal></span></div>
                    <div class="stats-item"><span class="stats-label"><i class="fa-solid fa-ban" style="color:var(--accent-danger); margin-right:4px;"></i> Blocked Cards</span><span class="stats-value" style="color:var(--accent-danger);"><asp:Literal ID="litStatBlockedCards" runat="server">0</asp:Literal></span></div>
                </div>
            </div>

        </div>

        <!-- 3. Split Workspace Grid -->
        <div class="workspace-grid">
            
            <!-- Left Side: Search, Filters, and List -->
            <div class="browser-card">
                
                <div class="input-group-custom" style="margin-bottom:0;">
                    <i class="fa-solid fa-magnifying-glass input-icon"></i>
                    <asp:TextBox ID="txtSearchKey" runat="server" CssClass="form-control-custom" placeholder="Search by username, details, reference or log ID..." AutoPostBack="true" OnTextChanged="Filters_Changed"></asp:TextBox>
                </div>

                <div class="filters-expanded-box">
                    <div class="filters-row">
                        <div>
                            <span class="filter-label-custom">Start Date</span>
                            <asp:TextBox ID="txtStartDate" runat="server" CssClass="form-control-custom" TextMode="Date" AutoPostBack="true" OnTextChanged="Filters_Changed"></asp:TextBox>
                        </div>
                        <div>
                            <span class="filter-label-custom">End Date</span>
                            <asp:TextBox ID="txtEndDate" runat="server" CssClass="form-control-custom" TextMode="Date" AutoPostBack="true" OnTextChanged="Filters_Changed"></asp:TextBox>
                        </div>
                    </div>
                    <div class="filters-row">
                        <div>
                            <span class="filter-label-custom">System Module</span>
                            <uc:DropDown ID="ddlModule" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" />
                        </div>
                        <div>
                            <span class="filter-label-custom">Specific Action</span>
                            <uc:DropDown ID="ddlAction" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" />
                        </div>
                    </div>
                    <div class="filters-row">
                        <div>
                            <span class="filter-label-custom">Performed By</span>
                            <uc:DropDown ID="ddlPerformedBy" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" />
                        </div>
                        <div>
                            <span class="filter-label-custom">Event Status</span>
                            <uc:DropDown ID="ddlStatus" runat="server" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" />
                        </div>
                    </div>
                </div>

                <!-- Record browser list -->
                <div class="browser-list-container">
                    <asp:Repeater ID="rptAuditRecords" runat="server" OnItemCommand="rptAuditRecords_ItemCommand">
                        <ItemTemplate>
                            <asp:LinkButton ID="btnSelectAudit" runat="server" CommandName="SelectAudit" CommandArgument='<%# Eval("AuditLogId") %>'
                                            CssClass='<%# Eval("AuditLogId").ToString() == Convert.ToString(Session["AdminSelectedAuditId"]) ? "audit-item-btn selected-item" : "audit-item-btn" %>'>
                                <div class="row-flex">
                                    <div class="row-title">
                                        <%# GetCategoryIcon(Eval("Module").ToString()) %> <%# Eval("Action") %>
                                    </div>
                                    <span class='<%# "badge badge-" + Eval("Status").ToString().ToLower() %>'><%# Eval("Status") %></span>
                                </div>
                                <div class="row-sub">Operator: <strong><%# Eval("Username") %></strong> (<%# Eval("RoleName") %>)</div>
                                <div class="row-flex" style="margin-top: 0.2rem; margin-bottom: 0;">
                                    <span class="row-sub">🕒 <%# Eval("Timestamp", "{0:HH:mm:ss}") %> | <%# Eval("Module") %></span>
                                    <span class="row-metric"><%# GetLogMetric(Eval("Details").ToString(), Eval("EntityId").ToString()) %></span>
                                </div>
                            </asp:LinkButton>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phEmptyList" runat="server" Visible="false">
                        <div style="text-align: center; color: var(--text-secondary); padding: 4rem 1rem; display: flex; flex-direction: column; align-items: center; gap: 1rem;">
                            <i class="fa-solid fa-shoe-prints" style="font-size: 2.5rem; color: var(--text-muted); opacity: 0.5;"></i>
                            <p style="margin: 0; font-size: 0.9rem;">No audit footprint records found matching filter parameters.</p>
                        </div>
                    </asp:PlaceHolder>
                </div>
            </div>

            <!-- Right Side: Details Inspector (ReadOnly) -->
            <div class="inspector-card">
                
                <asp:PlaceHolder ID="phNoSelection" runat="server">
                    <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 440px; text-align: center;">
                        <i class="fa-solid fa-magnifying-glass-chart" style="font-size: 3rem; color: var(--text-muted); margin-bottom: 1rem;"></i>
                        <h3 style="color: var(--text-primary); margin-bottom: 4px;">Log Investigation Unit</h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; max-width: 320px;">Select an entry from the list browser on the left to pull its full immutable system logs footprint.</p>
                    </div>
                </asp:PlaceHolder>

                <asp:PlaceHolder ID="phSelectionDetails" runat="server" Visible="false">
                    
                    <!-- General Information -->
                    <div class="inspector-section">
                        <div class="section-header"><i class="fa-solid fa-circle-info"></i> General Log Information</div>
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-label">Audit Log ID</span><span class="detail-value">#<asp:Literal ID="litDetId" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Date & Time</span><span class="detail-value"><asp:Literal ID="litDetTimestamp" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">System Module</span><span class="detail-value"><asp:Literal ID="litDetModule" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Action Performed</span><span class="detail-value"><asp:Literal ID="litDetAction" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Outcome Status</span><span class="detail-value"><asp:Literal ID="litDetStatus" runat="server"></asp:Literal></span></div>
                        </div>
                    </div>

                    <!-- Actor Info -->
                    <div class="inspector-section">
                        <div class="section-header"><i class="fa-solid fa-user-shield"></i> Operator (Actor) Details</div>
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-label">Performed By</span><span class="detail-value"><asp:Literal ID="litDetUsername" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Role Classification</span><span class="detail-value"><asp:Literal ID="litDetRole" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">System User ID</span><span class="detail-value"><asp:Literal ID="litDetUserId" runat="server"></asp:Literal></span></div>
                        </div>
                    </div>

                    <!-- Target Info -->
                    <div class="inspector-section">
                        <div class="section-header"><i class="fa-solid fa-crosshairs"></i> Target (Affected Entity)</div>
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-label">Target Entity Name</span><span class="detail-value"><asp:Literal ID="litDetEntityName" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Target Entity ID Reference</span><span class="detail-value" style="font-family:monospace;"><asp:Literal ID="litDetEntityId" runat="server"></asp:Literal></span></div>
                        </div>
                    </div>

                    <!-- Event Context Details -->
                    <div class="inspector-section">
                        <div class="section-header"><i class="fa-solid fa-envelope-open-text"></i> Event Information & Payload Details</div>
                        <div style="background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); border-radius: 10px; padding: 1.25rem;">
                            <span class="detail-label">Logged Footprint Description</span>
                            <span class="detail-value-pre"><asp:Literal ID="litDetDetails" runat="server"></asp:Literal></span>
                        </div>
                    </div>

                    <!-- Metadata -->
                    <div class="inspector-section">
                        <div class="section-header"><i class="fa-solid fa-gears"></i> Diagnostic Metadata Parameters</div>
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-label">Diagnostic Context IP</span><span class="detail-value"><asp:Literal ID="litDetIP" runat="server"></asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-label">Audit Log Immutability State</span><span class="detail-value" style="color:var(--accent-success);">LOCKED / SIGNED (READONLY)</span></div>
                        </div>
                    </div>

                </asp:PlaceHolder>

            </div>
        </div>

    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
