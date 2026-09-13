<%@ Page Title="Accounts" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Accounts.aspx.cs" Inherits="banking_frontend.Customer.Accounts" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Accounts.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <asp:UpdatePanel ID="updAccountsWorkspace" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- 1. Page Header -->
            <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 1.5rem; flex-wrap: wrap; margin-bottom: 1.5rem;">
                <div>
                    <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">My Accounts</h1>
                    <p style="color: var(--text-secondary); font-size: 0.95rem;">Manage and review all of your bank accounts.</p>
                </div>
                <div style="display: flex; align-items: center; gap: 1rem; flex-wrap: wrap;">
                    <asp:Button ID="btnShowOpenAccountModal" runat="server" Text="Open New Account" CssClass="btn-auth-submit no-loader" data-no-loader="true" style="padding: 10px 20px; font-size: 0.88rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClientClick="openNewAccountModal(); return false;" OnClick="btnShowOpenAccountModal_Click" />
            <div class="counter-badges-row">
                <asp:Panel ID="pnlPendingRequestPill" runat="server" Visible="false" class="counter-pill" style="border-color: rgba(245, 158, 11, 0.2); background: rgba(245, 158, 11, 0.05); color: var(--accent-warning); display: inline-flex; align-items: center;">
                    <i class="fa-solid fa-clock-rotate-left" style="color: var(--accent-warning); margin-right: 6px;"></i>
                    <span>Another Account Request: Pending</span>
                </asp:Panel>
                <div class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-wallet" style="color: var(--accent-primary); margin-right: 6px;"></i><asp:Literal ID="litTotalAccountsCount" runat="server">0 Accounts</asp:Literal></div>
                <div class="counter-pill" style="border-color: rgba(16,185,129,0.2);"><i class="fa-solid fa-circle-check" style="color: var(--accent-success); margin-right: 6px;"></i><asp:Literal ID="litActiveAccountsCount" runat="server">0 Active</asp:Literal></div>
                <div class="counter-pill"><asp:Literal ID="litSavingsAccountsCount" runat="server">0 Savings</asp:Literal></div>
                <div class="counter-pill"><asp:Literal ID="litCurrentAccountsCount" runat="server">0 Current</asp:Literal></div>
            </div>
        </div>
    </div>

    <!-- Feedback Alerts -->
    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-top: 1rem; margin-bottom: 1rem;">
        <i class="fa-solid fa-circle-check"></i>
        <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
    </asp:Panel>
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-top: 1rem; margin-bottom: 1rem;">
        <i class="fa-solid fa-circle-exclamation"></i>
        <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- 2. Portfolio Summary -->
    <div class="portfolio-summary-bar">
        <div class="portfolio-metric">
            <span class="portfolio-metric-label">Total Balance</span>
            <span class="portfolio-metric-value" style="color: var(--text-primary);"><asp:Literal ID="litTotalBalance" runat="server">&#8377;0.00</asp:Literal></span>
        </div>
        <div class="portfolio-metric">
            <span class="portfolio-metric-label">Savings Balance</span>
            <span class="portfolio-metric-value" style="color: var(--accent-primary);"><asp:Literal ID="litSavingsBalance" runat="server">&#8377;0.00</asp:Literal></span>
        </div>
        <div class="portfolio-metric">
            <span class="portfolio-metric-label">Current Balance</span>
            <span class="portfolio-metric-value" style="color: var(--accent-warning);"><asp:Literal ID="litCurrentBalance" runat="server">&#8377;0.00</asp:Literal></span>
        </div>
        <div class="portfolio-metric">
            <span class="portfolio-metric-label">Primary Account</span>
            <span class="portfolio-metric-value" style="font-size: 1rem; font-weight: 600;"><asp:Literal ID="litPrimaryAccount" runat="server">Checking Account</asp:Literal></span>
        </div>
    </div>

    <!-- 3. Account Selector Grid -->
    <div class="accounts-grid">
        <asp:Repeater ID="rptAccounts" runat="server" OnItemCommand="rptAccounts_ItemCommand">
            <ItemTemplate>
                <div class='<%# "account-card-custom " + (Eval("IsActiveContext").ToString() == "True" ? "active-card " : "") + (Eval("Status").ToString() == "Closed" ? "closed-card " : "") + (Eval("Status").ToString() == "Frozen" ? "frozen-card " : "") %>'>
                    <div>
                        <div class="card-header-flex">
                            <div style="display: flex; gap: 6px; align-items: center; flex-wrap: wrap;">
                                <span class='<%# "account-type-badge badge-" + Eval("DisplayType").ToString().ToLower() %>'>
                                    <%# Eval("DisplayType") %>
                                </span>
                                <span class='<%# "account-type-badge " + (Eval("Status").ToString() == "Frozen" ? "badge-frozen" : (Eval("Status").ToString() == "Closed" ? "badge-closed" : "badge-fd")) %>' style='<%# Eval("Status").ToString() == "Active" ? "display:none;" : "" %>'>
                                    <%# Eval("Status") %>
                                </span>
                                <div style="font-size: 0.75rem; color: var(--text-muted); margin-top: 4px; width: 100%;">
                                    Ref: <%# Eval("DisplayId") %>
                                </div>
                            </div>
                            <i class='<%# Eval("DisplayType").ToString() == "FD" ? "fa-solid fa-piggy-bank" : "fa-solid fa-wallet" %>' style="color: var(--text-muted); font-size: 1.25rem;"></i>
                        </div>
                        <div style="font-size: 0.8rem; color: var(--text-secondary);">
                            <%# Eval("DisplayType").ToString() == "FD" ? "Invested Principal" : "Available Balance" %>
                        </div>
                        <div style="font-size: 1.8rem; font-weight: 700; font-family: var(--font-heading); color: var(--text-primary); margin: 0.25rem 0;">
                            &#8377;<%# Eval("Balance", "{0:N2}") %>
                        </div>
                        <div style="font-size: 0.8rem; color: var(--text-muted); margin-bottom: 1.5rem;">
                            <%# Eval("DisplayType").ToString() == "FD" ? "Yields " + Eval("Rate", "{0:N2}") + "% | Maturing " + Eval("MaturityDate", "{0:yyyy-MM-dd}") : "APY Rate: " + Eval("Rate", "{0:N2}") + "%" %>
                        </div>
                    </div>

                    <div>
                        <asp:PlaceHolder ID="phAction" runat="server" Visible='<%# Eval("IsActiveContext").ToString() == "False" %>'>
                            <asp:Button ID="btnActivate" runat="server" Text="Set as Active Account" CssClass="btn-activate-account" CommandName="Activate" CommandArgument='<%# Eval("SelectValue") %>' />
                        </asp:PlaceHolder>
                        <asp:PlaceHolder ID="phActiveLabel" runat="server" Visible='<%# Eval("IsActiveContext").ToString() == "True" %>'>
                            <div class="active-label-tag">
                                <i class="fa-solid fa-circle-check"></i> Active Context
                            </div>
                        </asp:PlaceHolder>
                    </div>
                </div>
            </ItemTemplate>
        </asp:Repeater>
    </div>

    <!-- Selected Account Details Unified Workspace (sections 4-10) -->
    <asp:PlaceHolder ID="phSelectedAccountDetails" runat="server" Visible="false">
        <div class="selected-account-details-container">
            <h2 style="font-size: 1.65rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.6rem; display: flex; align-items: center; gap: 0.6rem;">
                <i class="fa-solid fa-square-poll-vertical" style="color: var(--accent-primary); font-size: 1.8rem;"></i>
                <span>Selected Account Details</span>
            </h2>
            <p style="color: var(--text-secondary); font-size: 0.98rem; margin-bottom: 2rem;">Complete status indicators, operational limits, rules, and actions for the current selected context.</p>
            
            <div class="details-grid-sub">
                <!-- 4. Selected Account Overview -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-circle-info"></i> Overview</h3>
                    <div class="details-section-grid">
                        <div class="details-grid-item">
                            <span class="details-grid-label">Account Number</span>
                            <span class="details-grid-value val-mono val-blue"><asp:Literal ID="litSelAccNumber" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Account Type</span>
                            <span class="details-grid-value val-gold"><asp:Literal ID="litSelAccType" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Customer Number</span>
                            <span class="details-grid-value val-mono"><asp:Literal ID="litSelCustNumber" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Primary Holder</span>
                            <span class="details-grid-value"><asp:Literal ID="litSelHolder" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Available Balance</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litSelBalance" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Status</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litSelStatus" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Primary</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litSelPrimary" runat="server">No</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Opened Date</span>
                            <span class="details-grid-value val-mono"><asp:Literal ID="litSelOpened" runat="server">N/A</asp:Literal></span>
                        </div>
                    </div>
                </div>

                <!-- 5. Financial Details -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-coins"></i> Financial Details</h3>
                    <div class="details-section-grid">
                        <div class="details-grid-item">
                            <span class="details-grid-label">Available Balance</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litFinAvailable" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Ledger Balance</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litFinLedger" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Minimum Balance</span>
                            <span class="details-grid-value val-danger"><asp:Literal ID="litFinMinBal" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Interest Rate</span>
                            <span class="details-grid-value val-gold"><asp:Literal ID="litFinInterest" runat="server">0.00%</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Interest Eligible</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litFinEligible" runat="server">No</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Daily Transfer Limit</span>
                            <span class="details-grid-value val-warning"><asp:Literal ID="litFinLimit" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>
                    </div>
                </div>

                <!-- 6. Account Configuration -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-gears"></i> Configuration</h3>
                    <div class="details-section-grid">
                        <div class="details-grid-item">
                            <span class="details-grid-label">Account Type</span>
                            <span class="details-grid-value val-gold"><asp:Literal ID="litConfType" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Currency</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litConfCurrency" runat="server">USD (&#8377;)</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Primary Account</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litConfPrimary" runat="server">No</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Account Nickname</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litConfNickname" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Created Date</span>
                            <span class="details-grid-value val-mono"><asp:Literal ID="litConfCreated" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Last Updated</span>
                            <span class="details-grid-value val-mono"><asp:Literal ID="litConfUpdated" runat="server">N/A</asp:Literal></span>
                        </div>
                    </div>
                </div>

                <!-- 7. Account Rules & Limits -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-list-check"></i> Rules & Limits</h3>
                    <div class="details-section-grid">
                        <div class="details-grid-item">
                            <span class="details-grid-label">Minimum Balance</span>
                            <span class="details-grid-value val-danger"><asp:Literal ID="litRuleMinBal" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Daily Transfer Limit</span>
                            <span class="details-grid-value val-warning"><asp:Literal ID="litRuleLimit" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Withdrawals Allowed</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litRuleWithdrawal" runat="server">Yes</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Deposits Allowed</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litRuleDeposit" runat="server">Yes</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Transfers Allowed</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litRuleTransfers" runat="server">Yes</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Interest Applicable</span>
                            <span class="details-grid-value val-blue"><asp:Literal ID="litRuleInterest" runat="server">Yes</asp:Literal></span>
                        </div>
                    </div>
                </div>

                <!-- 8. Account Status -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-shield-halved"></i> Status</h3>
                    <div class="details-section-grid">
                        <div class="details-grid-item">
                            <span class="details-grid-label">Current Status</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litStatStatus" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Freeze Status</span>
                            <span class="details-grid-value val-danger"><asp:Literal ID="litStatFreeze" runat="server">No</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Transaction Status</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litStatTx" runat="server">Allowed</asp:Literal></span>
                        </div>
                        <div class="details-grid-item">
                            <span class="details-grid-label">Account Health</span>
                            <span class="details-grid-value val-green"><asp:Literal ID="litStatHealth" runat="server">Good Standing</asp:Literal></span>
                        </div>
                    </div>
                </div>

                <!-- Nominees Section -->
                <div class="details-section-box">
                    <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:0.4rem;">
                        <h3 class="details-section-title" style="margin-bottom:0; border-bottom:none; padding-bottom:0;"><i class="fa-solid fa-users"></i> Nominees</h3>
                        <asp:Button ID="btnOpenNomineeModal" runat="server" Text="Register Nominee" CssClass="btn-auth-submit" style="padding: 6px 12px; font-size: 0.75rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover));" OnClick="btnOpenNomineeModal_Click" />
                    </div>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0 1.25rem; border-radius: 2px;" />

                    <asp:Repeater ID="rptNominees" runat="server" OnItemCommand="rptNominees_ItemCommand">
                        <HeaderTemplate>
                            <div class="nominees-list-container">
                        </HeaderTemplate>
                        <ItemTemplate>
                            <div class="profile-row" style="padding: 0.75rem 0; border-bottom: 1px solid var(--glass-border); margin-bottom:0.5rem; display: flex; justify-content: space-between; align-items: center;">
                                <div style="display:flex; flex-direction:column; gap:2px;">
                                    <span style="font-weight:700; color:var(--text-primary); font-size:1.1rem;">
                                        <%# Eval("NomineeName") %>
                                    </span>
                                    <span style="font-size:0.85rem; color:var(--text-secondary);">
                                        <%# Eval("Relationship") %> &bull; <%# Convert.ToBoolean(Eval("IsPrimary")) ? "Primary" : "Secondary" %>
                                    </span>
                                </div>
                                <div style="display:flex; align-items:center; gap:8px;">
                                    <asp:LinkButton ID="btnSetPrimary" runat="server" CommandName="SetPrimary" CommandArgument='<%# Eval("NomineeId") %>' CssClass="btn-activate-account" style="padding: 4px 8px; font-size: 0.75rem; border-color: var(--accent-primary); color: var(--accent-primary); text-decoration: none; display: inline-block; width: auto;" Visible='<%# !Convert.ToBoolean(Eval("IsPrimary")) %>'>Set Primary</asp:LinkButton>
                                    <asp:LinkButton ID="btnDeleteNominee" runat="server" CommandName="DeleteNominee" CommandArgument='<%# Eval("NomineeId") %>' CssClass="action-delete-btn" style="color:var(--accent-danger); border: 1px solid rgba(239,68,68,0.2); padding: 4px 8px; font-size:0.75rem; border-radius: 8px; background: rgba(239,68,68,0.05); text-decoration:none;" OnClientClick="return confirm('Are you sure you want to remove this nominee?');">
                                        <i class="fa-solid fa-trash-can"></i>
                                    </asp:LinkButton>
                                </div>
                            </div>
                        </ItemTemplate>
                        <FooterTemplate>
                            </div>
                        </FooterTemplate>
                    </asp:Repeater>

                    <asp:Panel ID="pnlNoNominees" runat="server" style="padding:1.5rem 1rem; border:1px dashed var(--glass-border); border-radius:8px; text-align:center; font-size:0.85rem; color:var(--text-muted);">
                        No registered nominees assigned to this account. Allocate nominees to protect estate distributions.
                    </asp:Panel>
                </div>

                <!-- 9. Quick Operations (Deposit/Withdraw Simulation) -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-money-bill-transfer"></i> Quick Operations</h3>
                    <p style="color: var(--text-secondary); font-size: 0.8rem; margin-bottom: 1.25rem;">Simulate immediate deposit or withdrawal of funds to this account.</p>
                    
                    <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 1.25rem; align-items: flex-end;">
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.95rem; color: var(--text-primary); display: block; margin-bottom: 0.6rem; font-weight: 600;">Amount (&#8377;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-dollar-sign input-icon"></i>
                                <asp:TextBox ID="txtOpAmount" runat="server" CssClass="form-control-custom" placeholder="e.g. 500"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvOpAmount" runat="server" ControlToValidate="txtOpAmount" ErrorMessage="Amount is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="QuickOpGroup" />
                            <asp:RangeValidator ID="rvOpAmount" runat="server" ControlToValidate="txtOpAmount" MinimumValue="1" MaximumValue="250000" Type="Double" ErrorMessage="Amount must be between &#8377;1 and &#8377;1,00,000 for Savings (&#8377;2,50,000 for Current)." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="QuickOpGroup" />
                        </div>

                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.95rem; color: var(--text-primary); display: block; margin-bottom: 0.6rem; font-weight: 600;">Description / Remarks</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-align-left input-icon"></i>
                                <asp:TextBox ID="txtOpRemarks" runat="server" CssClass="form-control-custom" placeholder="e.g. Cash Deposit Simulation"></asp:TextBox>
                            </div>
                        </div>

                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem;">
                            <asp:Button ID="btnExecuteDeposit" runat="server" Text="Deposit Funds" CssClass="btn-auth-submit" style="background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); padding: 10px; margin-top:0;" ValidationGroup="QuickOpGroup" formnovalidate="formnovalidate" OnClick="btnExecuteDeposit_Click" />
                            <asp:Button ID="btnExecuteWithdraw" runat="server" Text="Withdraw Funds" CssClass="btn-auth-submit" style="background: linear-gradient(135deg, #ea580c 0%, #dc2626 100%); padding: 10px; margin-top:0;" ValidationGroup="QuickOpGroup" formnovalidate="formnovalidate" OnClick="btnExecuteWithdraw_Click" />
                        </div>
                    </div>
                </div>

                <!-- 10. Account Actions -->
                <div class="details-section-box">
                    <h3 class="details-section-title"><i class="fa-solid fa-hand-holding-hand"></i> Actions</h3>
                    
                    <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 1.5rem; align-items: flex-end;">
                        <!-- Rename Nickname -->
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.95rem; color: var(--text-primary); display: block; margin-bottom: 0.6rem; font-weight: 600;">Rename Account Nickname</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-pen-clip input-icon"></i>
                                <asp:TextBox ID="txtRenameNickname" runat="server" CssClass="form-control-custom" placeholder="e.g. Salary Account" style="padding-right: 60px;"></asp:TextBox>
                                <asp:Button ID="btnRenameAccount" runat="server" Text="Save" CssClass="btn-auth-submit" style="position: absolute; right: 0; top: 0; bottom: 0; padding: 0 15px; font-size: 0.8rem; width: auto; min-width: auto; border-radius: 0 8px 8px 0;" ValidationGroup="RenameAccGroup" formnovalidate="formnovalidate" OnClick="btnRenameAccount_Click" />
                            </div>
                            <asp:RequiredFieldValidator ID="rfvRenameNickname" runat="server" ControlToValidate="txtRenameNickname" ErrorMessage="Nickname is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="RenameAccGroup" />
                        </div>

                        <!-- Main Buttons -->
                        <div style="display: flex; gap: 0.75rem;">
                            <asp:Button ID="btnViewLedger" runat="server" Text="View Ledger" CssClass="btn-auth-submit" OnClick="btnViewLedger_Click" style="padding: 10px; flex: 1; margin-top: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover));" />
                            <asp:Button ID="btnDownloadAccStatement" runat="server" Text="Download CSV" CssClass="btn-activate-account no-loader" data-no-loader="true" OnClick="btnDownloadAccStatement_Click" style="padding: 10px; flex: 1;" />
                        </div>

                        <!-- Danger Zone Buttons -->
                        <div style="display: flex; flex-direction: column; gap: 0.4rem;">
                            <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem;">
                                <asp:Button ID="btnRequestFreeze" runat="server" Text="Freeze Account" CssClass="btn-auth-submit" CausesValidation="false" formnovalidate="formnovalidate" style="background: rgba(245, 158, 11, 0.1); border: 1px solid rgba(245, 158, 11, 0.2); color: var(--accent-warning); padding: 10px; margin-top: 0;" OnClick="btnRequestFreeze_Click" />
                                <asp:Button ID="btnCloseAccount" runat="server" Text="Close Account" CssClass="btn-auth-submit" CausesValidation="false" formnovalidate="formnovalidate" style="background: rgba(239, 68, 68, 0.1); border: 1px solid rgba(239, 68, 68, 0.2); color: var(--accent-danger); padding: 10px; margin-top: 0;" OnClick="btnCloseAccount_Click" />
                            </div>
                            <asp:Label ID="lblDangerZoneError" runat="server" CssClass="error-message" Visible="false" style="display:block; margin-top: 0.35rem;"></asp:Label>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </asp:PlaceHolder>

    <!-- 12. Information Panel -->
    <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
        <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-question" style="color: var(--accent-primary);"></i> Quick Information Desk</h4>
        <ul style="padding-left: 1.25rem; line-height: 1.6;">
            <li><strong>Savings Accounts</strong> accrue interest at 4.00% APY and are intended for long-term reserves.</li>
            <li><strong>Checking Accounts</strong> support higher transfer volumes and feature zero minimum balances on transaction routing.</li>
            <li>Fixed Deposit portfolios can be opened directly on the Fixed Deposit panel. Need a secondary deposit context? Open a checking or savings account above.</li>
        </ul>
    </div>
    <!-- Nominee Registration Modal Dialogue Box -->
    <asp:Panel ID="pnlNomineeModal" runat="server" Visible="false" style="position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; display: flex; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 500px; box-shadow: var(--shadow-lg); position: relative;">
            <!-- Close Button -->
            <asp:LinkButton ID="btnCloseNomineeModal" runat="server" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; text-decoration: none;" OnClick="btnCloseNomineeModal_Click">
                <i class="fa-solid fa-xmark"></i>
            </asp:LinkButton>

            <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                <i class="fa-solid fa-user-plus" style="color: var(--accent-primary);"></i>
                <span>Register Account Nominee</span>
            </h3>
            <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0 1.25rem; border-radius: 2px;" />

            <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Nominee Legal Name</label>
                    <asp:TextBox ID="txtNomineeName" runat="server" CssClass="form-control-custom" placeholder="e.g. Sarah Connor"></asp:TextBox>
                    <asp:RequiredFieldValidator ID="rfvNomineeName" runat="server" ControlToValidate="txtNomineeName" ErrorMessage="Nominee legal name is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="NomineeGroup" />
                    <asp:RegularExpressionValidator ID="revNomineeName" runat="server" ControlToValidate="txtNomineeName" ValidationExpression="^[a-zA-Z\s\.\'-]{2,50}$" ErrorMessage="Nominee name must be 2-50 letters." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="NomineeGroup" />
                </div>
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Relationship</label>
                    <uc:DropDown ID="ddlNomRelation" runat="server" />
                </div>
                <div style="display:flex; align-items:center; gap:0.5rem;">
                    <asp:CheckBox ID="chkPrimaryNominee" runat="server" style="transform: scale(1.1);" />
                    <label for="<%= chkPrimaryNominee.ClientID %>" style="font-size:0.82rem; color:var(--text-secondary); cursor:pointer;">Mark as Primary Nominee (Receives 100% distribution)</label>
                </div>
            </div>

            <div style="display:flex; justify-content:flex-end; gap:0.75rem;">
                <asp:Button ID="btnCancelNominee" runat="server" Text="Cancel" CssClass="btn-secondary-custom" style="padding: 10px 20px; font-size: 0.85rem;" OnClick="btnCloseNomineeModal_Click" />
                <asp:Button ID="btnSubmitNominee" runat="server" Text="Register Nominee" CssClass="btn-auth-submit" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0;" ValidationGroup="NomineeGroup" formnovalidate="formnovalidate" OnClick="btnSubmitNominee_Click" />
            </div>
        </div>
    </asp:Panel>
        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnDownloadAccStatement" />
        </Triggers>
    </asp:UpdatePanel>

    <!-- Request Open Account Modal Dialogue Box -->
    <asp:Panel ID="pnlOpenAccountModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 500px; box-shadow: var(--shadow-lg); position: relative;">
            <asp:UpdatePanel ID="updOpenAccountModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <!-- Close Button -->
                    <button type="button" class="no-loader" data-no-loader="true" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeNewAccountModal();">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-folder-plus" style="color: var(--accent-primary);"></i>
                        <span>Open a New Yield Account</span>
                    </h3>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0 1.25rem; border-radius: 2px;" />

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Account Class Type</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-list-check input-icon"></i>
                                <uc:DropDown ID="ddlNewAccType" runat="server" />
                            </div>
                        </div>
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Initial Funding Deposit (&#8377;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                <asp:TextBox ID="txtNewAccDeposit" runat="server" CssClass="form-control-custom" placeholder="e.g. 100.00"></asp:TextBox>
                            </div>
                            <asp:Label ID="lblNewAccDepositError" runat="server" CssClass="error-message" Visible="false" style="display:block; margin-top:0.35rem;"></asp:Label>
                            <asp:RequiredFieldValidator ID="rfvNewAccDeposit" runat="server" ControlToValidate="txtNewAccDeposit" ErrorMessage="Initial deposit amount is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="OpenAccGroup" />
                            <asp:RangeValidator ID="rvNewAccDeposit" runat="server" ControlToValidate="txtNewAccDeposit" MinimumValue="1" MaximumValue="10000000" Type="Double" ErrorMessage="Please enter a valid deposit amount." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="OpenAccGroup" />
                        </div>
                    </div>

                    <div style="display:flex; justify-content:flex-end; gap:0.75rem;">
                        <button type="button" class="btn-secondary-custom no-loader" data-no-loader="true" style="padding: 10px 20px; font-size: 0.85rem; cursor: pointer;" onclick="closeNewAccountModal();">Cancel</button>
                        <asp:Button ID="btnOpenNewAccount" runat="server" Text="Create Account Securely" CssClass="btn-auth-submit no-loader" ClientIDMode="Static" data-no-loader="true" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; cursor: pointer;" ValidationGroup="OpenAccGroup" formnovalidate="formnovalidate" OnClick="btnOpenNewAccount_Click" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        function openNewAccountModal() {
            if (typeof Page_BlockSubmit !== 'undefined') {
                Page_BlockSubmit = false;
            }
            var modal = document.getElementById('pnlOpenAccountModal');
            if (modal) {
                modal.style.display = 'flex';
            }
            var dep = document.getElementById('<%= txtNewAccDeposit.ClientID %>');
            if (dep) dep.value = '';
            var err = document.getElementById('<%= lblNewAccDepositError.ClientID %>');
            if (err) {
                err.style.display = 'none';
                err.innerText = '';
            }
            if (typeof hideGlobalLoader === 'function') {
                hideGlobalLoader();
            }
            return false;
        }

        function closeNewAccountModal() {
            var modal = document.getElementById('pnlOpenAccountModal');
            if (modal) {
                modal.style.display = 'none';
            }
            return false;
        }
    </script>
</asp:Content>
