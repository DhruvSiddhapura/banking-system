<%@ Page Title="Account Details Ledger" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="AccountDetails.aspx.cs" Inherits="banking_frontend.Customer.AccountDetails" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/AccountDetails.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <asp:UpdatePanel ID="updLedgerWorkspace" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- 1. Page Header -->
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
                <div>
                    <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Transaction Ledger & Statements</h1>
                    <p style="color: var(--text-secondary); font-size: 0.95rem;">Review complete transaction history and export official account statements.</p>
                </div>
                <div>
                    <asp:Literal ID="litOverTitleBadge" runat="server"></asp:Literal>
                </div>
            </div>

            <!-- Feedback Alerts -->
            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-exclamation"></i>
                <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
            </asp:Panel>

            <!-- 2. Active Account Context Bar -->
            <div class="context-bar-card">
                <div class="metric-glow" style="top:-30px; left:-30px; width:120px; height:120px; background: radial-gradient(circle, rgba(37, 99, 235, 0.08) 0%, transparent 70%); pointer-events: none;"></div>
                <div class="context-stat-box">
                    <span class="context-stat-label">Active Context Account</span>
                    <span class="context-stat-value" style="font-family: monospace; color: var(--accent-primary);"><asp:Literal ID="litAccNumber" runat="server">N/A</asp:Literal></span>
                </div>
                <div class="context-stat-box">
                    <span class="context-stat-label">Classification Type</span>
                    <span class="context-stat-value"><asp:Literal ID="litAccType" runat="server">Checking</asp:Literal></span>
                </div>
                <div class="context-stat-box">
                    <span class="context-stat-label">Verified Ledger Balance</span>
                    <span class="context-stat-value" style="color: var(--accent-success);"><asp:Literal ID="litAccBalance" runat="server">&#8377;0.00</asp:Literal></span>
                </div>
                <div class="context-stat-box">
                    <span class="context-stat-label">Audit Status</span>
                    <span class="account-type-badge badge-savings" style="font-size: 0.65rem; padding: 2px 8px; margin-top:2px;">
                        <asp:Literal ID="litAccStatus" runat="server">Active</asp:Literal>
                    </span>
                </div>
            </div>

            <!-- Main split workspace -->
            <div class="ledger-workspace-grid">
                <!-- LEFT: Filters and Table Ledger -->
                <div>
                    <!-- 3. Ledger Filter Section -->
                    <div class="ledger-filter-panel">
                        <h3 style="font-size: 1.15rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.4rem; display: flex; align-items: center; gap: 6px;"><i class="fa-solid fa-filter" style="color: var(--accent-primary);"></i> Ledger Query Filters</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0 1.25rem; border-radius: 2px;" />
                        
                        <div class="filter-inputs-grid">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Action Type</label>
                                <uc:DropDown ID="ddlFilterType" runat="server" />
                            </div>

                            <div style="display:grid; grid-template-columns: 1fr 1fr; gap:0.5rem;">
                                <div class="form-group-custom" style="margin-bottom:0;">
                                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">From Date</label>
                                    <asp:TextBox ID="txtFromDate" runat="server" TextMode="Date" CssClass="form-control-custom" style="padding: 8px 10px !important; font-size: 0.82rem !important;"></asp:TextBox>
                                </div>
                                <div class="form-group-custom" style="margin-bottom:0;">
                                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">To Date</label>
                                    <asp:TextBox ID="txtToDate" runat="server" TextMode="Date" CssClass="form-control-custom" style="padding: 8px 10px !important; font-size: 0.82rem !important;"></asp:TextBox>
                                </div>
                            </div>
                        </div>

                        <div class="filter-inputs-grid" style="border-top: 1px dashed var(--glass-border); padding-top:1.25rem;">
                            <div style="display:grid; grid-template-columns: 1fr 1fr; gap:0.5rem;">
                                <div class="form-group-custom" style="margin-bottom:0;">
                                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Min Amount (&#8377;)</label>
                                    <asp:TextBox ID="txtMinAmount" runat="server" CssClass="form-control-custom" placeholder="e.g. 100" style="padding: 8px 10px !important; font-size: 0.82rem !important;"></asp:TextBox>
                                    <asp:RegularExpressionValidator ID="revMinAmount" runat="server" ControlToValidate="txtMinAmount" ValidationExpression="^\d+(\.\d{1,2})?$" ErrorMessage="Enter a valid amount." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="LedgerFilterGroup" />
                                </div>
                                <div class="form-group-custom" style="margin-bottom:0;">
                                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Max Amount (&#8377;)</label>
                                    <asp:TextBox ID="txtMaxAmount" runat="server" CssClass="form-control-custom" placeholder="e.g. 5000" style="padding: 8px 10px !important; font-size: 0.82rem !important;"></asp:TextBox>
                                    <asp:RegularExpressionValidator ID="revMaxAmount" runat="server" ControlToValidate="txtMaxAmount" ValidationExpression="^\d+(\.\d{1,2})?$" ErrorMessage="Enter a valid amount." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="LedgerFilterGroup" />
                                </div>
                            </div>

                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Search Reference / ID</label>
                                <asp:TextBox ID="txtSearchRef" runat="server" CssClass="form-control-custom" placeholder="e.g. TXN-194829" style="padding: 8px 10px !important; font-size: 0.82rem !important;"></asp:TextBox>
                            </div>
                        </div>

                        <div style="display:flex; justify-content:flex-end; gap:0.5rem; margin-top:1.5rem;">
                            <asp:Button ID="btnClearFilters" runat="server" Text="Clear Filters" CssClass="btn-secondary-custom no-loader" data-no-loader="true" style="padding:8px 16px; font-size:0.85rem;" OnClick="btnClearFilters_Click" />
                            <asp:Button ID="btnApplyFilters" runat="server" Text="Apply Filter Query" CssClass="btn-auth-submit no-loader" data-no-loader="true" style="padding:8px 24px; font-size:0.85rem; width:auto; margin-top:0;" ValidationGroup="LedgerFilterGroup" formnovalidate="formnovalidate" OnClick="btnApplyFilters_Click" />
                        </div>
                    </div>

                    <!-- 4. Transaction Ledger Table -->
                    <div class="table-panel">
                        <div class="table-panel-title" style="border-bottom: none; margin-bottom: 0.5rem; padding: 0;">
                            <span style="font-family: var(--font-heading); font-weight: 600; font-size: 1.15rem; display: block;"><i class="fa-solid fa-list-ol"></i> Ledger Entries Journal</span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0.25rem 1.1rem; border-radius: 2px;" />

                        <div class="table-responsive-wrapper" style="max-height: 480px; overflow-y: auto; overflow-x: auto; border-radius: 8px;">
                            <asp:GridView ID="gvFullLedger" runat="server" AutoGenerateColumns="False" CssClass="txn-table" GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="CreatedAt" HeaderText="Date & Time" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                                    
                                    <asp:TemplateField HeaderText="Type">
                                        <ItemTemplate>
                                            <span class='badge-txn <%# Convert.ToBoolean(Eval("IsCredit")) ? "badge-txn-credit" : "badge-txn-debit" %>'>
                                                <i class='<%# Convert.ToBoolean(Eval("IsCredit")) ? "fa-solid fa-arrow-down-left" : "fa-solid fa-arrow-up-right" %>'></i>
                                                <%# Eval("TransactionType") %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:BoundField DataField="TransactionNumber" HeaderText="Ref Number" ItemStyle-Font-Bold="true" />
                                    
                                    <asp:TemplateField HeaderText="Remarks">
                                        <ItemTemplate>
                                            <span style="color: var(--text-secondary);"><%# Eval("Remarks") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Amount">
                                        <ItemTemplate>
                                            <span style='font-weight: 600; color: <%# Convert.ToBoolean(Eval("IsCredit")) ? "var(--accent-success)" : "var(--accent-danger)" %>;'>
                                                <%# Convert.ToBoolean(Eval("IsCredit")) ? "+" : "-" %>&#8377;<%# Eval("Amount", "{0:N2}") %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Running Balance">
                                        <ItemTemplate>
                                            <span style="font-weight: 600; color: var(--text-primary);">
                                                &#8377;<%# Eval("RunningBalance", "{0:N2}") %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:BoundField DataField="Status" HeaderText="Status" />
                                </Columns>
                                <EmptyDataTemplate>
                                    <div style="text-align: center; color: var(--text-secondary); padding: 4rem 0;">
                                        <i class="fa-solid fa-receipt" style="font-size: 3rem; margin-bottom: 0.75rem; opacity: 0.4; color: var(--text-muted);"></i>
                                        <h4 style="color:var(--text-primary); font-size:1.1rem; margin-bottom:0.25rem;">No Ledger Records Found</h4>
                                        <p style="font-size:0.85rem;">Modify search criteria or filters to locate entries.</p>
                                    </div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>
                </div>

                <!-- RIGHT: Exports and Summary strip -->
                <div>
                    <!-- 5. Statement Export Section -->
                    <div class="sidebar-card-box">
                        <h3 class="sidebar-card-title"><i class="fa-solid fa-file-invoice"></i> Statement Exporter</h3>
                        <p style="font-size: 0.8rem; color: var(--text-secondary); line-height:1.5; margin-bottom:1rem;">Generate and download certified digital account statements directly from the system ledger.</p>
                        
                        <div class="form-group-custom" style="margin-bottom:0.75rem;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Statement Scope</label>
                            <uc:DropDown ID="ddlExportScope" runat="server" />
                        </div>

                        <div class="form-group-custom" style="margin-bottom:1.25rem;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">File Format</label>
                            <uc:DropDown ID="ddlExportFormat" runat="server" />
                        </div>

                        <div style="margin-top:0.5rem;">
                            <asp:Button ID="btnDownloadStatement" runat="server" Text="Download Statement File" CssClass="btn-auth-submit no-loader" data-no-loader="true" style="padding:11px; width:100%; margin-top:0;" OnClick="btnDownloadStatement_Click" />
                        </div>
                    </div>

                    <!-- 6. Ledger Summary Strip -->
                    <div class="sidebar-card-box">
                        <h3 class="sidebar-card-title"><i class="fa-solid fa-chart-pie"></i> Ledger Summary</h3>
                        <p style="font-size: 0.8rem; color: var(--text-secondary); line-height:1.5; margin-bottom:1rem;">Summarizes calculations for the active set of filtered ledger items.</p>

                        <div class="profile-row" style="font-size:0.82rem; padding:0.6rem 0;">
                            <span class="profile-label">Total Transactions</span>
                            <strong class="profile-value" style="color:var(--text-primary);"><asp:Literal ID="litSummaryTotalCount" runat="server">0</asp:Literal></strong>
                        </div>
                        <div class="profile-row" style="font-size:0.82rem; padding:0.6rem 0;">
                            <span class="profile-label">Total Credits (+)</span>
                            <strong class="profile-value" style="color:var(--accent-success);"><asp:Literal ID="litSummaryTotalCredits" runat="server">&#8377;0.00</asp:Literal></strong>
                        </div>
                        <div class="profile-row" style="font-size:0.82rem; padding:0.6rem 0;">
                            <span class="profile-label">Total Debits (-)</span>
                            <strong class="profile-value" style="color:var(--accent-danger);"><asp:Literal ID="litSummaryTotalDebits" runat="server">&#8377;0.00</asp:Literal></strong>
                        </div>
                        <div class="profile-row" style="font-size:0.82rem; padding:0.6rem 0;">
                            <span class="profile-label">Total Regulatory Fees</span>
                            <strong class="profile-value" style="color:var(--text-primary);"><asp:Literal ID="litSummaryTotalFees" runat="server">&#8377;0.00</asp:Literal></strong>
                        </div>
                        <div class="profile-row" style="font-size:0.82rem; padding:0.6rem 0;">
                            <span class="profile-label">Interest Earned</span>
                            <strong class="profile-value" style="color:var(--accent-gold);"><asp:Literal ID="litSummaryInterestEarned" runat="server">&#8377;0.00</asp:Literal></strong>
                        </div>
                        <div class="profile-row" style="font-size:0.85rem; padding:0.75rem 0; border-top:1px solid var(--glass-border); margin-top:0.5rem;">
                            <span class="profile-label" style="font-weight:600;">Net Cash Flow</span>
                            <asp:Literal ID="litSummaryNetCashFlow" runat="server">&#8377;0.00</asp:Literal>
                        </div>
                    </div>
                </div>
            </div>
        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnDownloadStatement" />
        </Triggers>
    </asp:UpdatePanel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
</asp:Content>
