<%@ Page Title="Administration Center" Language="C#" MasterPageFile="~/Layouts/Admin.master" AutoEventWireup="true" CodeBehind="ActionAndDetailsCenter.aspx.cs" Inherits="banking_frontend.Admin.ActionAndDetailsCenter" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Admin/ActionAndDetailsCenter.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="AdminContent" runat="server">
    <div class="admin-center-container">

        <!-- 1. Header & Summary Grid -->
        <div class="workspace-header">
            <div class="header-title-box">
                <h1>Administration Center</h1>
                <p>Selected Scope: <strong><asp:Literal ID="litScopeTitle" runat="server">Customers</asp:Literal></strong> &bull; <asp:Literal ID="litRecordCount" runat="server">0</asp:Literal> Records Available</p>
            </div>
            
            <!-- 2. Segmented Entity Selector -->
            <div class="entity-segmented-bar">
                <asp:LinkButton ID="btnSelCustomer" runat="server" CssClass="segment-btn active-segment" OnClick="EntitySelector_Click" CommandArgument="Customer">
                    <i class="fa-solid fa-users"></i> Customers
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelAccount" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="Account">
                    <i class="fa-solid fa-vault"></i> Accounts
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelCard" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="Card">
                    <i class="fa-solid fa-credit-card"></i> Cards
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelLoan" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="Loan">
                    <i class="fa-solid fa-hand-holding-dollar"></i> Loans
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelFD" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="FD">
                    <i class="fa-solid fa-piggy-bank"></i> Fixed Deposits
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelBeneficiary" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="Beneficiary">
                    <i class="fa-solid fa-user-group"></i> Beneficiaries
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelTransaction" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="Transaction">
                    <i class="fa-solid fa-money-bill-transfer"></i> Transactions
                </asp:LinkButton>
                <asp:LinkButton ID="btnSelUser" runat="server" CssClass="segment-btn" OnClick="EntitySelector_Click" CommandArgument="User">
                    <i class="fa-solid fa-user-shield"></i> Users
                </asp:LinkButton>
            </div>
        </div>

        <div class="entity-summary-row">
            <asp:Panel ID="pnlCard1" runat="server" CssClass="summary-card">
                <span class="summary-card-label"><asp:Literal ID="litSumLabel1" runat="server">Total Customers</asp:Literal></span>
                <span class="summary-card-value"><asp:Literal ID="litSumVal1" runat="server">0</asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlCard2" runat="server" CssClass="summary-card">
                <span class="summary-card-label"><asp:Literal ID="litSumLabel2" runat="server">Active</asp:Literal></span>
                <span class="summary-card-value" style="color:var(--accent-success);"><asp:Literal ID="litSumVal2" runat="server">0</asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlCard3" runat="server" CssClass="summary-card">
                <span class="summary-card-label"><asp:Literal ID="litSumLabel3" runat="server">Inactive</asp:Literal></span>
                <span class="summary-card-value" style="color:var(--accent-danger);"><asp:Literal ID="litSumVal3" runat="server">0</asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlCard4" runat="server" CssClass="summary-card">
                <span class="summary-card-label"><asp:Literal ID="litSumLabel4" runat="server">Verified KYC</asp:Literal></span>
                <span class="summary-card-value" style="color:var(--accent-success);"><asp:Literal ID="litSumVal4" runat="server">0</asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlCard5" runat="server" CssClass="summary-card">
                <span class="summary-card-label"><asp:Literal ID="litSumLabel5" runat="server">Pending KYC</asp:Literal></span>
                <span class="summary-card-value" style="color:var(--accent-warning);"><asp:Literal ID="litSumVal5" runat="server">0</asp:Literal></span>
            </asp:Panel>
        </div>

        <!-- Success & Error Alert Banners -->
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success">
            <i class="fa-solid fa-circle-check"></i>
            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
        </asp:Panel>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- 4. Main Split Workspace Grid -->
        <div class="workspace-grid">
            <!-- Left Panel: Entity Browser -->
            <div class="browser-card">
                <div class="search-row">
                    <div class="input-group-custom" style="margin-bottom:0; flex-grow:1;">
                        <i class="fa-solid fa-magnifying-glass input-icon"></i>
                        <asp:TextBox ID="txtSearchKey" runat="server" CssClass="form-control-custom" placeholder="Search by name/email..." AutoPostBack="true" OnTextChanged="txtSearchKey_TextChanged"></asp:TextBox>
                    </div>
                    <div style="min-width: 150px;">
                        <uc:DropDown ID="ddlFilter1" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged" />
                    </div>
                    <div ID="divFilter2" runat="server" style="min-width: 150px;">
                        <uc:DropDown ID="ddlFilter2" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged" />
                    </div>
                </div>

                <!-- Record browser list -->
                <div class="browser-list-container">
                    <asp:Repeater ID="rptRecords" runat="server" OnItemCommand="rptRecords_ItemCommand">
                        <ItemTemplate>
                            <asp:LinkButton ID="btnSelectRecord" runat="server" CommandName="SelectRecord" CommandArgument='<%# Eval("Id") %>'
                                            CssClass='<%# Eval("Id").ToString() == Convert.ToString(Session["AdminSelectedRecordId"]) ? "record-item-btn selected-item" : "record-item-btn" %>'>
                                
                                <!-- 1. Customer Template Row -->
                                <asp:PlaceHolder ID="phRowCustomer" runat="server" Visible='<%# SelectedEntity == "Customer" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-user"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub">No: <%# Eval("SubText1") %> &bull; Email: <%# Eval("SubText2") %></div>
                                    <div class="row-sub">Phone: <%# Eval("MetricText") %> &bull; Status: <%# Eval("StatusLabel") %></div>
                                </asp:PlaceHolder>

                                <!-- 2. Account Template Row -->
                                <asp:PlaceHolder ID="phRowAccount" runat="server" Visible='<%# SelectedEntity == "Account" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-vault"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub"><%# Eval("SubText1") %> Account &bull; Owner: <%# Eval("SubText2") %></div>
                                    <div class="row-flex" style="margin-top:0.25rem; margin-bottom:0;">
                                        <span class="row-sub">Opened: <%# Eval("MetricText") %></span>
                                        <span class="row-metric" style="color:var(--accent-success);"><%# Eval("BalanceText") %></span>
                                    </div>
                                </asp:PlaceHolder>

                                <!-- 3. Card Template Row -->
                                <asp:PlaceHolder ID="phRowCard" runat="server" Visible='<%# SelectedEntity == "Card" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-credit-card"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub"><%# Eval("SubText1") %> &bull; Acc: <%# Eval("SubText2") %></div>
                                    <div class="row-sub">Daily Limit: <%# Eval("BalanceText") %> &bull; Expiry: <%# Eval("MetricText") %></div>
                                </asp:PlaceHolder>

                                <!-- 4. Loan Template Row -->
                                <asp:PlaceHolder ID="phRowLoan" runat="server" Visible='<%# SelectedEntity == "Loan" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-hand-holding-dollar"></i> Loan #<%# Eval("Id") %> &bull; <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub">Applied Amt: <%# Eval("SubText1") %> &bull; Rate: <%# Eval("SubText2") %>%</div>
                                    <div class="row-flex" style="margin-top:0.25rem; margin-bottom:0;">
                                        <span class="row-sub">Applied Date: <%# Eval("MetricText") %></span>
                                        <span class="row-metric" style="color:var(--accent-danger);">Rem: <%# Eval("BalanceText") %></span>
                                    </div>
                                </asp:PlaceHolder>

                                <!-- 5. Fixed Deposit Template Row -->
                                <asp:PlaceHolder ID="phRowFD" runat="server" Visible='<%# SelectedEntity == "FD" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-piggy-bank"></i> FD #<%# Eval("Id") %> &bull; <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub">Principal: <%# Eval("SubText1") %> &bull; Rate: <%# Eval("SubText2") %>%</div>
                                    <div class="row-flex" style="margin-top:0.25rem; margin-bottom:0;">
                                        <span class="row-sub">Maturity: <%# Eval("MetricText") %></span>
                                        <span class="row-metric" style="color:var(--accent-success);">MatAmt: <%# Eval("BalanceText") %></span>
                                    </div>
                                </asp:PlaceHolder>

                                <!-- 6. Beneficiary Template Row -->
                                <asp:PlaceHolder ID="phRowBeneficiary" runat="server" Visible='<%# SelectedEntity == "Beneficiary" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-user-group"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub">Acc: <%# Eval("SubText1") %> &bull; Owner: <%# Eval("SubText2") %></div>
                                    <div class="row-sub">Bank: <%# Eval("MetricText") %></div>
                                </asp:PlaceHolder>

                                <!-- 7. Transaction Template Row -->
                                <asp:PlaceHolder ID="phRowTransaction" runat="server" Visible='<%# SelectedEntity == "Transaction" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-money-bill-transfer"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub"><%# Eval("SubText1") %> &bull; Account: <%# Eval("SubText2") %></div>
                                    <div class="row-flex" style="margin-top:0.25rem; margin-bottom:0;">
                                        <span class="row-sub">Date: <%# Eval("MetricText") %></span>
                                        <span class="row-metric" style="color:var(--text-primary);"><%# Eval("BalanceText") %></span>
                                    </div>
                                </asp:PlaceHolder>

                                <!-- 8. User Template Row -->
                                <asp:PlaceHolder ID="phRowUser" runat="server" Visible='<%# SelectedEntity == "User" %>'>
                                    <div class="row-flex">
                                        <div class="row-title"><i class="fa-solid fa-user-shield"></i> <%# Eval("Name") %></div>
                                        <span class='<%# "badge badge-" + Eval("StatusClass") %>'><%# Eval("BadgeText") %></span>
                                    </div>
                                    <div class="row-sub">Email: <%# Eval("SubText1") %> &bull; Status: <%# Eval("SubText2") %></div>
                                    <div class="row-sub">Locked: <%# Eval("MetricText") %> &bull; Fails: <%# Eval("BalanceText") %></div>
                                </asp:PlaceHolder>

                            </asp:LinkButton>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phEmptyList" runat="server" Visible="false">
                        <p style="text-align: center; color: var(--text-secondary); padding: 3rem 0; font-size: 0.9rem;">No records matched the query.</p>
                    </asp:PlaceHolder>
                </div>
            </div>

            <!-- Right Panel: Record Details Inspector -->
            <div class="inspector-card">
                <asp:PlaceHolder ID="phNoSelection" runat="server">
                    <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 440px; text-align: center;">
                        <i class="fa-solid fa-search" style="font-size: 3rem; color: var(--text-muted); margin-bottom: 1rem;"></i>
                        <h3 style="color: var(--text-primary); margin-bottom: 4px;">No Record Selected</h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; max-width: 320px;">Select a row from the list browser on the left to inspect its detailed metrics and execute administrative controls.</p>
                    </div>
                </asp:PlaceHolder>

                <asp:PlaceHolder ID="phSelectionDetails" runat="server" Visible="false">
                    
                    <!-- DYNAMIC SUBDETAILS: 1. Customer Details -->
                    <asp:PlaceHolder ID="phDetailsCustomer" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-address-card"></i> Personal Information</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Customer ID</span><span class="detail-value"><asp:Literal ID="litCustId" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Full Name</span><span class="detail-value"><asp:Literal ID="litCustName" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Gender</span><span class="detail-value"><asp:Literal ID="litCustGender" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Date of Birth</span><span class="detail-value"><asp:Literal ID="litCustDOB" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">KYC Verification Status</span><span class="detail-value"><asp:Literal ID="litCustKYC" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Account Lock Status</span><span class="detail-value"><asp:Literal ID="litCustStatus" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-envelope"></i> Contact Details</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Email Address</span><span class="detail-value"><asp:Literal ID="litCustEmail" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Phone Number</span><span class="detail-value"><asp:Literal ID="litCustPhone" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-map-location-dot"></i> Primary Address</div>
                            <div class="nested-list-box">
                                <asp:Literal ID="litCustAddress" runat="server">No address registered.</asp:Literal>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-wallet"></i> Accounts Portfolio</div>
                            <div class="nested-list-box">
                                <asp:Repeater ID="rptCustAccounts" runat="server">
                                    <ItemTemplate>
                                        <div class="nested-item-card">
                                            <span><strong><%# Eval("AccountNumber") %></strong> (<%# Eval("AccountType") %>)</span>
                                            <span style="font-weight:700; color:var(--accent-success);"><%# Eval("Balance", "{0:₹#,##0.00}") %></span>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <asp:PlaceHolder ID="phCustNoAccounts" runat="server" Visible="false">
                                    <p style="font-size:0.8rem; color:var(--text-muted);">No linked accounts found.</p>
                                </asp:PlaceHolder>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 2. Account Details -->
                    <asp:PlaceHolder ID="phDetailsAccount" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-circle-info"></i> Account Specifications</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Account Number</span><span class="detail-value"><asp:Literal ID="litAccNo" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Account Category</span><span class="detail-value"><asp:Literal ID="litAccType" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Current Balance</span><span class="detail-value" style="color:var(--accent-success);"><asp:Literal ID="litAccBalance" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Required Min Balance</span><span class="detail-value"><asp:Literal ID="litAccMin" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Annual Interest Rate</span><span class="detail-value"><asp:Literal ID="litAccRate" runat="server"></asp:Literal>%</span></div>
                                <div class="detail-item"><span class="detail-label">Activation Date</span><span class="detail-value"><asp:Literal ID="litAccDate" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-user-tie"></i> Primary Portfolio Owner</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Owner Name</span><span class="detail-value"><asp:Literal ID="litAccOwnerName" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Customer Number</span><span class="detail-value" style="font-family:monospace;"><asp:Literal ID="litAccOwnerNo" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-credit-card"></i> Linked Digital Cards</div>
                            <div class="nested-list-box">
                                <asp:Repeater ID="rptAccCards" runat="server">
                                    <ItemTemplate>
                                        <div class="nested-item-card">
                                            <span><strong><%# Eval("CardNumberMasked") %></strong> (<%# Eval("CardHolderName") %>)</span>
                                            <span class='<%# "badge badge-" + Eval("Status").ToString().ToLower() %>'><%# Eval("Status") %></span>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <asp:PlaceHolder ID="phAccNoCards" runat="server" Visible="false">
                                    <p style="font-size:0.8rem; color:var(--text-muted);">No linked credit/debit cards found.</p>
                                </asp:PlaceHolder>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-list-check"></i> Recent Account Ledger Entries</div>
                            <table class="table-custom">
                                <thead>
                                    <tr>
                                        <th>Tx Number</th>
                                        <th>Type</th>
                                        <th>Amount</th>
                                        <th>Status</th>
                                        <th>Timestamp</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <asp:Repeater ID="rptAccTxns" runat="server">
                                        <ItemTemplate>
                                            <tr>
                                                <td><%# Eval("TransactionNumber") %></td>
                                                <td><%# Eval("TransactionType") %></td>
                                                <td style="font-weight:600;"><%# Eval("Amount", "{0:₹#,##0.00}") %></td>
                                                <td><span class='<%# "badge badge-" + Eval("Status").ToString().ToLower() %>'><%# Eval("Status") %></span></td>
                                                <td><%# Eval("CreatedAt", "{0:yyyy-MM-dd HH:mm}") %></td>
                                            </tr>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </tbody>
                            </table>
                            <asp:PlaceHolder ID="phAccNoTxns" runat="server" Visible="false">
                                <p style="font-size:0.8rem; color:var(--text-muted); text-align:center; padding:1.5rem 0;">No ledger activity records found.</p>
                            </asp:PlaceHolder>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 3. Card Details -->
                    <asp:PlaceHolder ID="phDetailsCard" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-credit-card"></i> Card Information</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Card Number</span><span class="detail-value"><asp:Literal ID="litCardNum" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Card Holder Name</span><span class="detail-value"><asp:Literal ID="litCardHolderName" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Expiry Date</span><span class="detail-value"><asp:Literal ID="litCardExpiry" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Daily Purchase Limit</span><span class="detail-value"><asp:Literal ID="litCardLimitVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Current Status</span><span class="detail-value"><asp:Literal ID="litCardStatusVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Date of Issue</span><span class="detail-value"><asp:Literal ID="litCardIssued" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-link"></i> Linked Financial Account</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Linked Account Number</span><span class="detail-value"><asp:Literal ID="litCardAccNo" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Account Category</span><span class="detail-value"><asp:Literal ID="litCardAccType" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 4. Loan Details -->
                    <asp:PlaceHolder ID="phDetailsLoan" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-wallet"></i> Loan Specifications</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Loan Account ID</span><span class="detail-value">#<asp:Literal ID="litLoanIdVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Total Principal Approved</span><span class="detail-value" style="color:var(--accent-success);"><asp:Literal ID="litLoanAmtVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Remaining Outstanding Balance</span><span class="detail-value" style="color:var(--accent-danger);"><asp:Literal ID="litLoanRemVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Annual Interest Rate</span><span class="detail-value"><asp:Literal ID="litLoanRateVal" runat="server"></asp:Literal>%</span></div>
                                <div class="detail-item"><span class="detail-label">Loan Term (Months)</span><span class="detail-value"><asp:Literal ID="litLoanTenureVal" runat="server"></asp:Literal> Months</span></div>
                                <div class="detail-item"><span class="detail-label">Date of Application</span><span class="detail-value"><asp:Literal ID="litLoanDateVal" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-user-tag"></i> Borrower Details</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Borrower Name</span><span class="detail-value"><asp:Literal ID="litLoanBorrower" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Processing Branch</span><span class="detail-value"><asp:Literal ID="litLoanBranchVal" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-calendar-days"></i> EMI Repayment Schedule</div>
                            <table class="table-custom">
                                <thead>
                                    <tr>
                                        <th>EMI No.</th>
                                        <th>Due Date</th>
                                        <th>Instalment Amt</th>
                                        <th>Status</th>
                                        <th>Paid Timestamp</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <asp:Repeater ID="rptLoanSchedule" runat="server">
                                        <ItemTemplate>
                                            <tr>
                                                <td><%# Eval("EMINumber") %></td>
                                                <td><%# Eval("DueDate", "{0:yyyy-MM-dd}") %></td>
                                                <td style="font-weight:600;"><%# Eval("EMIAmount", "{0:₹#,##0.00}") %></td>
                                                <td><span class='<%# "badge badge-" + Eval("Status").ToString().ToLower() %>'><%# Eval("Status") %></span></td>
                                                <td><%# Eval("PaidDate") != null ? Eval("PaidDate", "{0:yyyy-MM-dd HH:mm}") : "Unpaid" %></td>
                                            </tr>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </tbody>
                            </table>
                            <asp:PlaceHolder ID="phLoanNoSchedule" runat="server" Visible="false">
                                <p style="font-size:0.8rem; color:var(--text-muted); text-align:center; padding:1.5rem 0;">No EMI schedule records generated.</p>
                            </asp:PlaceHolder>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 5. Fixed Deposit Details -->
                    <asp:PlaceHolder ID="phDetailsFD" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-piggy-bank"></i> Fixed Deposit Details</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">FD Account ID</span><span class="detail-value">#<asp:Literal ID="litFdIdVal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Principal Deposit</span><span class="detail-value" style="color:var(--accent-success);"><asp:Literal ID="litFdPrincipal" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Annual Interest Rate</span><span class="detail-value"><asp:Literal ID="litFdRate" runat="server"></asp:Literal>%</span></div>
                                <div class="detail-item"><span class="detail-label">Term (Months)</span><span class="detail-value"><asp:Literal ID="litFdTenure" runat="server"></asp:Literal> Months</span></div>
                                <div class="detail-item"><span class="detail-label">Maturity Payout Amount</span><span class="detail-value" style="color:var(--accent-gold);"><asp:Literal ID="litFdMatAmt" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Maturity Date</span><span class="detail-value"><asp:Literal ID="litFdMatDate" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-link"></i> Linked Portfolios</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Depositor Name</span><span class="detail-value"><asp:Literal ID="litFdOwner" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Funding Account</span><span class="detail-value"><asp:Literal ID="litFdFundingAcc" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 6. Transaction Details -->
                    <asp:PlaceHolder ID="phDetailsTransaction" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-file-invoice"></i> Transaction Reference Info</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Transaction Reference</span><span class="detail-value" style="font-family:monospace;"><asp:Literal ID="litTxNum" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Transfer Amount</span><span class="detail-value" style="color:var(--accent-success);"><asp:Literal ID="litTxAmt" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Transaction Type</span><span class="detail-value"><asp:Literal ID="litTxType" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Status</span><span class="detail-value"><asp:Literal ID="litTxStatus" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Timestamp</span><span class="detail-value"><asp:Literal ID="litTxDate" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Administrative Remarks</span><span class="detail-value"><asp:Literal ID="litTxRemarks" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-arrows-spin"></i> Transfer Path</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Source Account</span><span class="detail-value"><asp:Literal ID="litTxFrom" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Destination Account</span><span class="detail-value"><asp:Literal ID="litTxTo" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 7. User Details -->
                    <asp:PlaceHolder ID="phDetailsUser" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-shield-halved"></i> Credential Specifications</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">User ID</span><span class="detail-value">#<asp:Literal ID="litUserId" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Username</span><span class="detail-value"><asp:Literal ID="litUserUsername" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Email Address</span><span class="detail-value"><asp:Literal ID="litUserEmail" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">System Role</span><span class="detail-value"><asp:Literal ID="litUserRole" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Registered Since</span><span class="detail-value"><asp:Literal ID="litUserDate" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-lock-open"></i> Login Status</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Is Locked</span><span class="detail-value"><asp:Literal ID="litUserLocked" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Failed Login Counter</span><span class="detail-value"><asp:Literal ID="litUserFails" runat="server"></asp:Literal> Attempt(s)</span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- DYNAMIC SUBDETAILS: 8. Beneficiary Details -->
                    <asp:PlaceHolder ID="phDetailsBeneficiary" runat="server" Visible="false">
                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-user-plus"></i> Beneficiary Specification</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Beneficiary ID</span><span class="detail-value">#<asp:Literal ID="litBenId" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Nickname</span><span class="detail-value"><asp:Literal ID="litBenNickname" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Type</span><span class="detail-value"><asp:Literal ID="litBenType" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Status</span><span class="detail-value"><asp:Literal ID="litBenStatus" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Target Account Number</span><span class="detail-value"><asp:Literal ID="litBenTargetAcc" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Target Bank Name</span><span class="detail-value"><asp:Literal ID="litBenBank" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">IFSC Code</span><span class="detail-value"><asp:Literal ID="litBenIFSC" runat="server"></asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-label">Registration Date</span><span class="detail-value"><asp:Literal ID="litBenDate" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>

                        <div class="inspector-section">
                            <div class="section-header"><i class="fa-solid fa-user-tie"></i> Account Creator</div>
                            <div class="details-grid">
                                <div class="detail-item"><span class="detail-label">Creator Customer Name</span><span class="detail-value"><asp:Literal ID="litBenCreator" runat="server"></asp:Literal></span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- 7. Administrative Controls Panel -->
                    <div class="actions-panel">
                        <div class="section-header"><i class="fa-solid fa-sliders"></i> Administrative Work Controls</div>
                        <div class="actions-btn-group">
                            
                            <!-- Customers Actions -->
                            <asp:LinkButton ID="btnActCustActivate" runat="server" CssClass="btn-action btn-action-primary" OnClick="Action_Click" CommandName="ActivateCustomer" Visible="false">
                                <i class="fa-solid fa-user-check"></i> Activate Account
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActCustDeactivate" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="DeactivateCustomer" Visible="false">
                                <i class="fa-solid fa-user-slash"></i> Deactivate Account
                            </asp:LinkButton>

                            <!-- Accounts Actions -->
                            <asp:LinkButton ID="btnActAccFreeze" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="FreezeAccount" Visible="false">
                                <i class="fa-solid fa-snowflake"></i> Freeze Account
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActAccUnfreeze" runat="server" CssClass="btn-action btn-action-primary" OnClick="Action_Click" CommandName="UnfreezeAccount" Visible="false">
                                <i class="fa-solid fa-fire"></i> Unfreeze Account
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActAccClose" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="CloseAccount" Visible="false">
                                <i class="fa-solid fa-rectangle-xmark"></i> Close Account
                            </asp:LinkButton>

                            <!-- Cards Actions -->
                            <asp:LinkButton ID="btnActCardBlock" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="BlockCard" Visible="false">
                                <i class="fa-solid fa-ban"></i> Block Card
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActCardUnblock" runat="server" CssClass="btn-action btn-action-primary" OnClick="Action_Click" CommandName="UnblockCard" Visible="false">
                                <i class="fa-solid fa-unlock-keyhole"></i> Unblock Card
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActCardReplace" runat="server" CssClass="btn-action btn-action-secondary" OnClick="Action_Click" CommandName="ReplaceCard" Visible="false">
                                <i class="fa-solid fa-rotate"></i> Dispatch Replacement
                            </asp:LinkButton>

                            <!-- Loans Actions -->
                            <asp:LinkButton ID="btnActLoanClose" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="CloseLoan" Visible="false">
                                <i class="fa-solid fa-file-signature"></i> Terminate / Settle Loan
                            </asp:LinkButton>

                            <!-- FDs Actions -->
                            <asp:LinkButton ID="btnActFdClose" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="CloseFD" Visible="false">
                                <i class="fa-solid fa-money-bill-wave"></i> Force Close Deposit
                            </asp:LinkButton>

                            <!-- Users Actions -->
                            <asp:LinkButton ID="btnActUserUnlock" runat="server" CssClass="btn-action btn-action-primary" OnClick="Action_Click" CommandName="UnlockUser" Visible="false">
                                <i class="fa-solid fa-lock-open"></i> Unlock User & Reset Counter
                            </asp:LinkButton>

                            <!-- Beneficiaries Actions -->
                            <asp:LinkButton ID="btnActBenDeactivate" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="DeactivateBeneficiary" Visible="false">
                                <i class="fa-solid fa-toggle-off"></i> Deactivate
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActBenActivate" runat="server" CssClass="btn-action btn-action-primary" OnClick="Action_Click" CommandName="ActivateBeneficiary" Visible="false">
                                <i class="fa-solid fa-toggle-on"></i> Activate
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnActBenRemove" runat="server" CssClass="btn-action btn-action-danger" OnClick="Action_Click" CommandName="RemoveBeneficiary" Visible="false">
                                <i class="fa-solid fa-trash-can"></i> Remove
                            </asp:LinkButton>

                        </div>
                    </div>

                    <!-- 8. Metadata Panel -->
                    <div class="metadata-panel">
                        <span><strong style="color: var(--text-muted); text-transform: uppercase; font-size: 0.72rem; margin-right: 4px; font-weight: 600;">State:</strong> <span style="font-weight: 600; color: var(--text-primary); font-size: 0.88rem;"><asp:Literal ID="litMetaState" runat="server">N/A</asp:Literal></span></span>
                        <span><strong style="color: var(--text-muted); text-transform: uppercase; font-size: 0.72rem; margin-right: 4px; font-weight: 600;">Last Action:</strong> <span style="font-weight: 600; color: var(--text-primary); font-size: 0.88rem;"><asp:Literal ID="litMetaTimestamp" runat="server">N/A</asp:Literal></span></span>
                    </div>

                </asp:PlaceHolder>
            </div>
        </div>

    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
