<%@ Page Title="Fixed Deposits Investments" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="FixedDeposits.aspx.cs" Inherits="banking_frontend.Customer.FixedDeposits" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/FixedDeposits.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <asp:UpdatePanel ID="updFDWorkspace" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- 1. Page Header -->
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
                <div>
                    <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Fixed Deposits Investments</h1>
                    <p style="color: var(--text-secondary); font-size: 0.95rem;">Grow your funds with guaranteed high-yield investment contracts.</p>
                </div>
                <div style="display: flex; gap: 1rem; align-items: center;">
                    <asp:Button ID="btnOpenCreateFDModal" runat="server" Text="+ Open Fixed Deposit" CssClass="btn-auth-submit" style="padding: 8px 18px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClick="btnOpenCreateFDModal_Click" data-no-loader="true" />
                    <span class="counter-pill" style="border-color: rgba(16,185,129,0.2);"><i class="fa-solid fa-chart-line" style="color: var(--accent-success); margin-right: 6px;"></i>Guaranteed Returns</span>
                </div>
            </div>

            <!-- Feedback Alerts -->
            <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-check"></i>
                <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-exclamation"></i>
                <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
            </asp:Panel>

            <!-- Empty State Splash -->
            <asp:Panel ID="pnlEmptyState" runat="server" Visible="false" style="text-align: center; padding: 3rem; background: var(--glass-bg); border: 1px solid var(--glass-border); border-radius: 16px; margin-top: 1.5rem;">
                <i class="fa-solid fa-seedling" style="font-size: 3.5rem; color: var(--text-muted); margin-bottom: 1.25rem;"></i>
                <h3 style="color: var(--text-primary); font-size: 1.25rem; margin-bottom: 0.5rem;">No Active Fixed Deposits</h3>
                <p style="color: var(--text-secondary); font-size: 0.9rem; margin-bottom: 1.5rem;">Start growing your savings with up to 8.00% APY guaranteed returns. Create your first contract below.</p>
                <asp:Button ID="btnOpenCreateFDModalEmpty" runat="server" Text="+ Open Fixed Deposit" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); margin: 0 auto; cursor: pointer;" OnClick="btnOpenCreateFDModal_Click" data-no-loader="true" />
            </asp:Panel>

            <asp:Panel ID="pnlFDWorkspace" runat="server">
                <!-- 2. Fixed Deposit Portfolio Card Selector -->
                <div class="fds-selector-grid">
                    <asp:Repeater ID="rptFDs" runat="server" OnItemCommand="rptFDs_ItemCommand">
                        <ItemTemplate>
                            <div class='<%# "fd-selector-card-custom " + (Eval("IsSelected").ToString() == "True" ? "selected-card" : "") %>' onclick="this.querySelector('.select-fd-trigger').click();">
                                <div>
                                    <div style="display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:0.75rem;">
                                        <span class="account-type-badge badge-fd" style="font-size:0.65rem; padding: 2px 6px;">
                                            FD-<%# Eval("FDId").ToString().PadLeft(6, '0') %>
                                        </span>
                                        <span class='<%# Eval("Status").ToString() == "Active" ? "account-type-badge badge-fd" : "account-type-badge badge-current" %>' style="font-size:0.65rem; padding: 2px 6px;">
                                            <%# Eval("Status") %>
                                        </span>
                                    </div>
                                    <div style="font-size:0.75rem; color:var(--text-secondary); font-weight:600; text-transform:uppercase; letter-spacing:0.5px; margin-bottom:4px;">
                                        Principal Investment
                                    </div>
                                    <div style="font-size:1.4rem; font-weight:700; color:var(--text-primary); margin-bottom:2px;">
                                        &#x20B9;<%# Eval("PrincipalAmount", "{0:N0}") %>
                                    </div>
                                    <div style="font-size:0.72rem; color:var(--text-muted); margin-bottom:12px;">
                                        Est. Maturity: &#x20B9;<%# Eval("MaturityAmount", "{0:N2}") %>
                                    </div>
                                </div>
                                <div style="display:flex; justify-content:space-between; border-top: 1px solid var(--glass-border); padding-top:0.75rem; font-size:0.78rem; color:var(--text-secondary);">
                                    <span>Rate: <strong><%# Eval("InterestRate") %>% APY</strong></span>
                                    <span style="font-weight:600; color:var(--accent-primary);">View details &rarr;</span>
                                </div>

                                <!-- Invisible selection trigger LinkButton -->
                                <asp:LinkButton ID="btnSelect" runat="server" CssClass="select-fd-trigger" style="display:none;" CommandName="SelectFD" CommandArgument='<%# Eval("FDId") %>' />
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>

                <!-- Selected FD Details workspace -->
                <div class="fd-details-workspace">
                    <h2 style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                        <i class="fa-solid fa-circle-info" style="color: var(--accent-primary);"></i>
                        <span>Selected Fixed Deposit Workspace</span>
                    </h2>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.75rem;">Modify metadata configurations or process settling/closure options on the active selected FD asset.</p>

                    <div class="fd-details-grid">
                        <!-- 3. Selected Fixed Deposit Details -->
                        <div class="fd-section-box">
                            <h3 class="fd-section-title"><i class="fa-solid fa-folder-open"></i> Investment Profile</h3>
                            <div class="fd-data-row">
                                <span class="fd-data-label">FD Number</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelFDId" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Linked Funding Account</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelLinkedAccount" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Created Date</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelCreatedDate" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Current Status</span>
                                <span class="fd-data-value" style="color: var(--accent-success);"><asp:Literal ID="litSelStatus" runat="server">Active</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">APY / Interest Rate</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelRate" runat="server">0.00%</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Original Tenure</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelTenure" runat="server">0 Months</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Maturity Date</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelMaturityDate" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Remaining Days</span>
                                <span class="fd-data-value" style="color: var(--accent-primary);"><asp:Literal ID="litSelRemainingDays" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Auto Renewal</span>
                                <span class="fd-data-value"><asp:Literal ID="litSelAutoRenewal" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Principal Invested</span>
                                <span class="fd-data-value" style="font-weight:700;"><asp:Literal ID="litSelPrincipal" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Current Value</span>
                                <span class="fd-data-value" style="color: var(--accent-success);"><asp:Literal ID="litSelCurrentVal" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Interest Earned</span>
                                <span class="fd-data-value" style="color: var(--accent-primary);"><asp:Literal ID="litSelInterestEarned" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                        </div>

                        <!-- 4. Deposit Performance -->
                        <div class="fd-section-box">
                            <h3 class="fd-section-title"><i class="fa-solid fa-chart-column"></i> Deposit Performance</h3>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Principal Amount</span>
                                <span class="fd-data-value" style="font-weight:700;"><asp:Literal ID="litPerfPrincipal" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Interest Earned (Accrued)</span>
                                <span class="fd-data-value" style="color: var(--accent-success);"><asp:Literal ID="litPerfInterestEarned" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                            <div class="fd-data-row">
                                <span class="fd-data-label">Current Total Value</span>
                                <span class="fd-data-value"><asp:Literal ID="litPerfCurrentValue" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>
                            <div class="fd-data-row" style="border-top:1px solid var(--glass-border); padding-top:8px; margin-top:8px;">
                                <span class="fd-data-label">Expected Maturity Value</span>
                                <span class="fd-data-value" style="color: var(--accent-primary); font-size:1rem; font-weight:700;"><asp:Literal ID="litPerfMaturityValue" runat="server">&#x20B9;0.00</asp:Literal></span>
                            </div>

                            <!-- Progress bar -->
                            <div class="progress-indicator-container" style="margin-top: 1.5rem;">
                                <div style="display:flex; justify-content:space-between; font-size:0.75rem; margin-bottom:4px;">
                                    <span style="color:var(--text-secondary);">Time Elapsed</span>
                                    <strong style="color:var(--accent-success);"><asp:Literal ID="litTimeElapsedPercent" runat="server">0%</asp:Literal></strong>
                                </div>
                                <div class="progress-bar-track">
                                    <asp:Literal ID="litTimeElapsedBar" runat="server"></asp:Literal>
                                </div>
                            </div>
                        </div>

                        <!-- 7. Contextual Actions -->
                        <div class="fd-section-box" style="display:flex; flex-direction:column; justify-content:space-between;">
                            <div>
                                <h3 class="fd-section-title"><i class="fa-solid fa-sliders"></i> Contextual Actions</h3>
                                <p style="font-size: 0.8rem; color: var(--text-secondary); line-height: 1.5; margin-bottom: 1rem;">Actions adjust automatically depending on current investment lifecycle parameters.</p>
                            </div>

                            <div style="display:flex; flex-direction:column; gap:0.5rem;">
                                <!-- Active Status Actions -->
                                <asp:PlaceHolder ID="phActiveActions" runat="server">
                                    <asp:Button ID="btnToggleAutoRenewal" runat="server" Text="Toggle Auto Renewal" CssClass="btn-auth-submit" style="padding:10px; width:100%; background:rgba(245, 158, 11, 0.1); border:1px solid rgba(245, 158, 11, 0.2); color:var(--accent-warning); margin-top:0;" OnClick="btnToggleAutoRenewal_Click" />
                                    <asp:Button ID="btnLiquidateFD" runat="server" Text="Liquidate Fixed Deposit" CssClass="btn-auth-submit" style="padding:10px; width:100%; background:rgba(239, 68, 68, 0.1); border:1px solid rgba(239, 68, 68, 0.2); color:var(--accent-danger); margin-top:0;" OnClick="btnLiquidateFD_Click" />
                                </asp:PlaceHolder>

                                <!-- Matured Status Actions -->
                                <asp:PlaceHolder ID="phMaturedActions" runat="server">
                                    <asp:Button ID="btnRenewMatured" runat="server" Text="Re-invest Principal & Interest" CssClass="btn-auth-submit" style="padding:10px; width:100%; background:linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); margin-top:0;" OnClick="btnRenewMatured_Click" />
                                    <asp:Button ID="btnSettleMatured" runat="server" Text="Settle Payout to Savings" CssClass="btn-auth-submit" style="padding:10px; width:100%; background:rgba(16, 185, 129, 0.1); border:1px solid rgba(16, 185, 129, 0.2); color:var(--accent-success); margin-top:0;" OnClick="btnSettleMatured_Click" />
                                </asp:PlaceHolder>

                                <!-- Closed/Settled Status State -->
                                <asp:PlaceHolder ID="phClosedActions" runat="server">
                                    <div style="text-align:center; padding:12px; background:rgba(255,255,255,0.03); border:1px solid var(--glass-border); border-radius:8px; font-size:0.8rem; color:var(--text-muted);">
                                        <i class="fa-solid fa-lock" style="margin-right:6px;"></i> Contract Terminated / Settled
                                    </div>
                                </asp:PlaceHolder>
                            </div>
                        </div>
                    </div>

                    <!-- 5. Deposit Timeline -->
                    <div class="timeline-container">
                        <h3 style="font-family: var(--font-heading); font-size: 1.1rem; font-weight: 600; color: var(--text-primary); display: flex; align-items: center; gap: 8px; margin-bottom: 0.5rem;">
                            <i class="fa-solid fa-timeline" style="color: var(--accent-primary);"></i>
                            <span>Investment Journey Tracker</span>
                        </h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <asp:Literal ID="litTimelineState" runat="server"></asp:Literal>
                    </div>

                    <!-- 8. Deposit History Ledger -->
                    <div class="table-panel" style="margin-top: 2rem; background: rgba(255,255,255,0.01); border:1px solid var(--glass-border); box-shadow:none; padding: 1.5rem; border-radius: 12px;">
                        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.5rem;">
                            <h3 style="font-family: var(--font-heading); font-size: 1.1rem; font-weight: 600; color: var(--text-primary); display: flex; align-items: center; gap: 8px; margin: 0;">
                                <i class="fa-solid fa-clock-rotate-left" style="color: var(--accent-primary);"></i>
                                <span>Fixed Deposit Lifecycle Logs</span>
                            </h3>
                            <span style="font-size: 0.75rem; color: var(--text-muted); background: rgba(255, 255, 255, 0.04); padding: 3px 8px; border-radius: 6px; border: 1px solid var(--glass-border);">
                                <i class="fa-solid fa-layer-group" style="margin-right: 4px;"></i>Audit Ledger
                            </span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <div class="fd-logs-scroll-container">
                            <asp:GridView ID="gvFDHistory" runat="server" AutoGenerateColumns="False" CssClass="txn-table fd-logs-table" GridLines="None">
                                <Columns>
                                    <asp:TemplateField HeaderText="Timestamp">
                                        <ItemTemplate>
                                            <span style="font-weight: 500; color: var(--text-secondary);"><%# Eval("Date") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Lifecycle Event">
                                        <ItemTemplate>
                                            <span class='<%# GetEventBadgeClass(Eval("Event").ToString()) %>' style="padding: 4px 8px; border-radius: 6px; font-size: 0.75rem; font-weight: 600; display: inline-block;">
                                                <%# Eval("Event") %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Details">
                                        <ItemTemplate>
                                            <span style="color: var(--text-muted); line-height: 1.4;"><%# Eval("Description") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Delta">
                                        <ItemTemplate>
                                            <span style='<%# GetDeltaStyle(Eval("Amount").ToString()) %>'><%# Eval("Amount") %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </ContentTemplate>
    </asp:UpdatePanel>

    <!-- Open New Fixed Deposit Modal Dialogue Box -->
    <asp:UpdatePanel ID="updCreateFDModal" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:Panel ID="pnlCreateFDModal" runat="server" Visible="false" style="position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; display: flex; align-items: center; justify-content: center;">
                <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 540px; box-shadow: var(--shadow-lg); position: relative; overflow: visible;">
                    <!-- Close Button -->
                    <asp:LinkButton ID="btnCloseCreateFDModal" runat="server" OnClick="btnCancelCreateFDModal_Click" CausesValidation="false" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;">
                        <i class="fa-solid fa-xmark"></i>
                    </asp:LinkButton>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-seedling" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                        <span>Open a New Fixed Deposit Contract</span>
                    </h3>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Secure a fixed high-yield return rate by locking assets for a specified duration.</p>
                    
                    <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <!-- Funding Asset Account -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Funding Asset Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlFundingAccount" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvFundingAccount" runat="server" 
                                ValidationGroup="CreateFDGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Investment Principal (₹) -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Investment Principal (&#x20B9;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-dollar-sign input-icon"></i>
                                <asp:TextBox ID="txtFDPrincipal" runat="server" CssClass="form-control-custom" placeholder="Min &#x20B9;1,000 - Max &#x20B9;1,00,00,000" ClientIDMode="Static" AutoPostBack="true" OnTextChanged="txtFDPrincipal_TextChanged" autocomplete="off"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvFDPrincipal" runat="server" 
                                ControlToValidate="txtFDPrincipal"
                                ValidationGroup="CreateFDGroup" 
                                Display="Dynamic" 
                                CssClass="error-message"
                                EnableClientScript="false" 
                                ErrorMessage="Principal investment amount is required."></asp:RequiredFieldValidator>
                            <asp:RegularExpressionValidator ID="revFDPrincipal" runat="server" 
                                ControlToValidate="txtFDPrincipal"
                                ValidationGroup="CreateFDGroup" 
                                ValidationExpression="^\d+(\.\d{1,2})?$" 
                                Display="Dynamic" 
                                CssClass="error-message"
                                EnableClientScript="false" 
                                ErrorMessage="Please enter a valid positive monetary amount (e.g. 1000 or 5000.00)."></asp:RegularExpressionValidator>
                            <asp:CustomValidator ID="cvFDPrincipal" runat="server" 
                                ValidationGroup="CreateFDGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Tenure / Rate Option -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Tenure Period / Yield Rate</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-hourglass-half input-icon"></i>
                                <uc:DropDown ID="ddlFDTenure" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlFDTenure_SelectedIndexChanged" />
                            </div>
                            <asp:CustomValidator ID="cvFDTenure" runat="server" 
                                ValidationGroup="CreateFDGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Checkboxes -->
                        <div style="display:flex; flex-direction:column; gap:0.5rem; margin-top:0.25rem;">
                            <div class="checkbox-custom">
                                <asp:CheckBox ID="chkAutoRenewal" runat="server" Text="Enable Auto-Renewal at Maturity" />
                            </div>
                            <div class="checkbox-custom">
                                <asp:CheckBox ID="chkTerms" runat="server" Text="I accept the early liquidation penalty rules & conditions." ClientIDMode="Static" AutoPostBack="true" OnCheckedChanged="chkTerms_CheckedChanged" />
                            </div>
                            <asp:CustomValidator ID="cvTerms" runat="server" 
                                ValidationGroup="CreateFDGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Live Preview calculation panel -->
                        <div class="live-preview-fd" style="margin-top:0.25rem;">
                            <div>
                                <span style="color:var(--text-secondary); font-size:0.75rem; display:block;">ESTIMATED YIELD RATE</span>
                                <strong id="spanLiveRate" style="color:var(--accent-primary); font-size:0.95rem;"><asp:Literal ID="litLiveRate" runat="server">6.50% APY</asp:Literal></strong>
                            </div>
                            <div style="text-align:right;">
                                <span style="color:var(--text-secondary); font-size:0.75rem; display:block;">ESTIMATED MATURITY TOTAL</span>
                                <strong id="spanLiveMaturity" style="color:var(--accent-primary); font-size:1.15rem;"><asp:Literal ID="litLiveMaturity" runat="server">&#x20B9;0.00</asp:Literal></strong>
                            </div>
                        </div>

                        <asp:CustomValidator ID="cvFDGeneralError" runat="server" 
                            ValidationGroup="CreateFDGroup" 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <!-- Submit Action -->
                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <asp:Button ID="btnCancelCreateFDModal" runat="server" Text="Cancel" OnClick="btnCancelCreateFDModal_Click" CausesValidation="false" CssClass="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" />
                        <asp:Button ID="btnCreateFD" runat="server" Text="Create Fixed Deposit" CssClass="btn-auth-submit" ClientIDMode="Static" ValidationGroup="CreateFDGroup" data-no-loader="true" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover));" OnClick="btnCreateFD_Click" />
                    </div>
                </div>
            </asp:Panel>
        </ContentTemplate>
    </asp:UpdatePanel>

    <!-- Close / Liquidate Fixed Deposit Destination Account Modal Dialogue Box -->
    <asp:UpdatePanel ID="updCloseFDModal" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:Panel ID="pnlCloseFDModal" runat="server" Visible="false" style="position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; display: flex; align-items: center; justify-content: center;">
                <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 540px; box-shadow: var(--shadow-lg); position: relative; overflow: visible;">
                    <!-- Close Button -->
                    <asp:LinkButton ID="btnCloseCloseFDModal" runat="server" OnClick="btnCancelCloseFDModal_Click" CausesValidation="false" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;">
                        <i class="fa-solid fa-xmark"></i>
                    </asp:LinkButton>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-money-bill-transfer" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                        <asp:Literal ID="litCloseModalHeading" runat="server">Liquidate Fixed Deposit</asp:Literal>
                    </h3>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Select the destination bank account where your current fixed deposit payout should be credited.</p>
                    
                    <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                    <!-- FD Details Summary Card -->
                    <div style="background: rgba(255, 255, 255, 0.03); border: 1px solid var(--glass-border); border-radius: 10px; padding: 1rem 1.25rem; margin-bottom: 1.25rem;">
                        <div style="display: flex; justify-content: space-between; margin-bottom: 0.5rem; font-size: 0.85rem;">
                            <span style="color: var(--text-muted);">Contract ID:</span>
                            <span style="font-weight: 600; color: var(--text-primary);"><asp:Literal ID="litCloseModalFDId" runat="server">FD-000000</asp:Literal></span>
                        </div>
                        <div style="display: flex; justify-content: space-between; margin-bottom: 0.5rem; font-size: 0.85rem;">
                            <span style="color: var(--text-muted);">Principal Investment:</span>
                            <span style="font-weight: 600; color: var(--text-primary);"><asp:Literal ID="litCloseModalPrincipal" runat="server">&#x20B9;0.00</asp:Literal></span>
                        </div>
                        <div style="display: flex; justify-content: space-between; font-size: 0.95rem; border-top: 1px solid var(--glass-border); padding-top: 0.5rem; margin-top: 0.5rem;">
                            <span style="color: var(--accent-success); font-weight: 600;">Current Maturity Payout:</span>
                            <span style="font-weight: 700; color: var(--accent-success);"><asp:Literal ID="litCloseModalPayout" runat="server">&#x20B9;0.00</asp:Literal></span>
                        </div>
                    </div>

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <!-- Destination Account Selection Dropdown -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Select Destination Credit Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlCloseDestinationAccount" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvCloseDestinationAccount" runat="server" 
                                ValidationGroup="CloseFDGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <asp:CustomValidator ID="cvCloseFDGeneralError" runat="server" 
                            ValidationGroup="CloseFDGroup" 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <!-- Submit Action Buttons -->
                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <asp:Button ID="btnCancelCloseFDModal" runat="server" Text="Cancel" OnClick="btnCancelCloseFDModal_Click" CausesValidation="false" CssClass="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" />
                        <asp:Button ID="btnConfirmCloseFD" runat="server" Text="Confirm Payout & Close" CssClass="btn-auth-submit" ValidationGroup="CloseFDGroup" data-no-loader="true" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-success), #059669);" OnClick="btnConfirmCloseFD_Click" />
                    </div>
                </div>
            </asp:Panel>
        </ContentTemplate>
    </asp:UpdatePanel>

    <!-- 6. Deposit Rules Informational Card -->
    <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
        <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-question" style="color: var(--accent-primary);"></i> Fixed Deposit Regulatory Rules</h4>
        <ul style="padding-left: 1.25rem; line-height: 1.6;">
            <li><strong>Principal Investment Limits:</strong> Minimum investment is **&#x20B9;1,000.00** and maximum contract cap is **&#x20B9;10,000,000.00 (&#x20B9;1 Crore)** per Fixed Deposit.</li>
            <li><strong>Premature Liquidation:</strong> Early terminations are allowed but forfeit the high-yield rate, adjusting payout interest down to the standard savings rate.</li>
            <li>Lock-in periods prevent any liquidation requests within **30 days** of contract provisioning.</li>
        </ul>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        // All Fixed Deposit modal operations and live yield calculations are handled server-side in C# (FixedDeposits.aspx.cs).
    </script>
</asp:Content>
