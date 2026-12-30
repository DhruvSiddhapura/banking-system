<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="banking_frontend.Auth.Dashboard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/Dashboard.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <asp:PlaceHolder ID="phNormalDashboard" runat="server">
        <!-- Top Greeting Header -->
        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 2rem; border-bottom: 1px solid var(--glass-border); padding-bottom: 1rem;">
            <div>
                <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">
                    Welcome back, <asp:Literal ID="litCustomerName" runat="server">Valued Customer</asp:Literal>!
                </h1>
                <p style="color: var(--text-secondary); font-size: 0.95rem;">Here is a real-time summary of your portfolios and alerts.</p>
            </div>
            <div style="text-align: right; font-size: 0.85rem; color: var(--text-muted);">
                <i class="fa-regular fa-clock" style="margin-right: 4px;"></i> Last Access: <asp:Literal ID="litLastLogin" runat="server">N/A</asp:Literal>
            </div>
        </div>

        <!-- Info Alerts -->
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
            <i class="fa-solid fa-circle-check"></i>
            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
        </asp:Panel>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- Accounts Horizontal Deck -->
        <div style="margin-bottom: 2rem; width: 100%; max-width: 100%; overflow: hidden;">
            <h3 style="font-family: var(--font-heading); font-weight: 600; color: var(--text-primary); font-size: 1.15rem; margin-bottom: 1rem; display: flex; align-items: center; gap: 0.5rem;">
                <i class="fa-solid fa-wallet" style="color: var(--accent-primary);"></i>
                <span>My Portfolios & Accounts</span>
            </h3>
            <asp:Repeater ID="rptAccountsSummary" runat="server">
                <HeaderTemplate>
                    <div style="display: flex; gap: 1.5rem; overflow-x: auto; padding-bottom: 1rem; -webkit-overflow-scrolling: touch; width: 100%; max-width: 100%; box-sizing: border-box;">
                </HeaderTemplate>
                <ItemTemplate>
                    <div class="metric-card" style="min-width: 290px; flex: 0 0 auto; padding: 1.5rem;">
                        <div class="metric-glow" style="background: radial-gradient(circle, rgba(37, 99, 235, 0.08) 0%, transparent 70%);"></div>
                        <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1rem;">
                            <span class="card-label" style="font-size: 0.75rem;"><%# Eval("AccountType") %> Account</span>
                            <span class='<%# "account-type-badge badge-" + Eval("Status").ToString().ToLower() %>' style="padding: 2px 8px; font-size: 0.7rem; border-radius: 4px;"><%# Eval("Status") %></span>
                        </div>
                        <div style="font-size: 1.6rem; font-weight: 700; color: var(--text-primary); margin-bottom: 0.25rem;">
                            &#8377;<%# Eval("Balance", "{0:N2}") %>
                        </div>
                        <div style="font-size: 0.8rem; color: var(--text-muted); margin-bottom: 1rem; font-family: monospace;">
                            xxxx <%# Eval("AccountNumber").ToString().Length > 4 ? Eval("AccountNumber").ToString().Substring(Eval("AccountNumber").ToString().Length - 4) : Eval("AccountNumber") %>
                        </div>
                        <div style="display: flex; gap: 1rem; border-top: 1px solid var(--glass-border); padding-top: 0.75rem; font-size: 0.8rem;">
                            <a href='<%# "../Customer/AccountDetails.aspx?accountId=" + Eval("AccountId") %>' style="color: var(--accent-primary); text-decoration: none; font-weight: 600; display: inline-flex; align-items: center; gap: 4px;">
                                <i class="fa-solid fa-arrow-right"></i> Ledger
                            </a>
                            <a href="../Customer/Transfer.aspx" style="color: var(--text-secondary); text-decoration: none; font-weight: 600; display: inline-flex; align-items: center; gap: 4px;">
                                <i class="fa-solid fa-paper-plane"></i> Send
                            </a>
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate>
                    </div>
                </FooterTemplate>
            </asp:Repeater>
        </div>

        <!-- TRANSACTIONAL ACCOUNT VIEW (SAVINGS / CURRENT) -->
        <asp:PlaceHolder ID="phTransactionalView" runat="server" Visible="false">
            <div class="dashboard-grid">
                <!-- Balance Metric Card -->
                <div class="metric-card db-balance">
                    <div class="metric-glow"></div>
                    <div class="card-label">Active Account Balance</div>
                    <div class="card-value">
                        <asp:Literal ID="litTransBalance" runat="server">&#8377;0.00</asp:Literal>
                    </div>
                    <div class="card-subtitle-custom">
                        <i class="fa-solid fa-circle-check" style="color: var(--accent-success);"></i>
                        <asp:Literal ID="litTransSub" runat="server">Savings Account | Number: ACCT49806127</asp:Literal>
                    </div>
                    
                    <!-- Dynamic Savings Interest Panel -->
                    <asp:PlaceHolder ID="phSavingsInterestPanel" runat="server" Visible="false">
                        <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 1.5rem; margin-top: 1.5rem; border-top: 1px solid var(--glass-border); padding-top: 1.5rem;">
                            <div>
                                <div class="card-label" style="font-size: 0.75rem;">Yield Rate (APY)</div>
                                <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-gold);">
                                    <asp:Literal ID="litSavingsRate" runat="server">0.00%</asp:Literal>
                                </div>
                            </div>
                            <div>
                                <div class="card-label" style="font-size: 0.75rem;">Interest Earned (YTD)</div>
                                <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-success);">
                                    <asp:Literal ID="litSavingsAccrued" runat="server">&#8377;0.00</asp:Literal>
                                </div>
                            </div>
                            <div>
                                <div class="card-label" style="font-size: 0.75rem;">Est. Daily Interest</div>
                                <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-primary);">
                                    <asp:Literal ID="litSavingsDaily" runat="server">&#8377;0.00</asp:Literal>
                                </div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <div style="margin-top: auto; display: flex; gap: 1rem; padding-top: 1.5rem;">
                        <a href="../Customer/Transfer.aspx" class="action-btn-dashboard action-btn-primary">
                            <i class="fa-solid fa-paper-plane"></i> Send Money
                        </a>
                        <a href="../Customer/AccountDetails.aspx" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border);">
                            <i class="fa-solid fa-list"></i> Full Ledger
                        </a>
                    </div>
                </div>

                <!-- Beneficiary Summary Contacts -->
                <div class="metric-card db-onetap" style="display: flex; flex-direction: column;">
                    <div class="metric-glow"></div>
                    <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; gap: 0.75rem;">
                        <i class="fa-solid fa-address-book" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                        <span style="font-family: var(--font-heading); font-weight: 600;">Beneficiary Summary</span>
                    </div>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                    
                    <!-- Beneficiary Summary Metrics -->
                    <div style="display: flex; gap: 1rem; margin-bottom: 1.25rem;">
                        <!-- Total Payees -->
                        <div style="flex: 1; background: rgba(255,255,255,0.02); border: 1px solid var(--glass-border); padding: 0.75rem 1rem; border-radius: 12px; display: flex; align-items: center; gap: 0.75rem;">
                            <div style="width: 32px; height: 32px; border-radius: 8px; background: rgba(37, 99, 235, 0.1); display: flex; align-items: center; justify-content: center; flex-shrink: 0;">
                                <i class="fa-solid fa-users" style="color: var(--accent-primary); font-size: 0.9rem;"></i>
                            </div>
                            <div>
                                <span style="font-size: 0.68rem; color: var(--text-muted); display: block; text-transform: uppercase; font-weight: 600; letter-spacing: 0.05em;">Total Payees</span>
                                <span style="font-size: 1.1rem; font-weight: 700; color: var(--text-primary);"><asp:Literal ID="litTotalPayees" runat="server">0</asp:Literal></span>
                            </div>
                        </div>
                        <!-- Active Payees -->
                        <div style="flex: 1; background: rgba(255,255,255,0.02); border: 1px solid var(--glass-border); padding: 0.75rem 1rem; border-radius: 12px; display: flex; align-items: center; gap: 0.75rem;">
                            <div style="width: 32px; height: 32px; border-radius: 8px; background: rgba(16, 185, 129, 0.1); display: flex; align-items: center; justify-content: center; flex-shrink: 0;">
                                <i class="fa-solid fa-user-check" style="color: var(--accent-success); font-size: 0.9rem;"></i>
                            </div>
                            <div>
                                <span style="font-size: 0.68rem; color: var(--text-muted); display: block; text-transform: uppercase; font-weight: 600; letter-spacing: 0.05em;">Active Payees</span>
                                <span style="font-size: 1.1rem; font-weight: 700; color: var(--accent-success);"><asp:Literal ID="litActivePayees" runat="server">0</asp:Literal></span>
                            </div>
                        </div>
                    </div>

                    <div style="display: flex; gap: 1rem; overflow-x: auto; padding-bottom: 0.5rem; -scrollbar-width: none; flex: 1; align-items: center;">
                        <asp:Repeater ID="rptQuickBeneficiaries" runat="server">
                            <ItemTemplate>
                                <a href="../Customer/Beneficiaries.aspx" style="text-align: center; cursor: pointer; flex: 0 0 auto; width: 100px; text-decoration: none; display: block;">
                                    <div style="width: 68px; height: 68px; border-radius: 16px; background: var(--bg-tertiary); border: 1px solid var(--glass-border); display: flex; align-items: center; justify-content: center; margin: 0 auto 10px; transition: all 0.2s;" class="beneficiary-avatar-hover">
                                        <i class="fa-solid fa-user-tag" style="color: var(--accent-primary); font-size: 1.6rem; filter: drop-shadow(0 2px 6px rgba(37, 99, 235, 0.2));"></i>
                                    </div>
                                    <div style="font-size: 0.88rem; color: var(--text-primary); font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding: 0 4px;" title='<%# Eval("Nickname") %>'>
                                        <%# Eval("Nickname") %>
                                    </div>
                                </a>
                            </ItemTemplate>
                            <FooterTemplate>
                                <asp:PlaceHolder ID="phNoBeneficiaries" runat="server" Visible='<%# rptQuickBeneficiaries.Items.Count == 0 %>'>
                                    <div style="text-align: center; width: 100%; color: var(--text-secondary); font-size: 0.8rem; padding: 10px 0;">
                                        No quick recipients.
                                    </div>
                                </asp:PlaceHolder>
                            </FooterTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <!-- Recent Transactions Ledger -->
                <div class="table-panel db-transactions">
                    <div class="table-panel-title">
                        <span>Recent Transactions</span>
                        <a href="../Customer/AccountDetails.aspx" style="font-size: 0.85rem; font-weight: 500;">View All <i class="fa-solid fa-chevron-right"></i></a>
                    </div>
                    
                    <asp:GridView ID="gvRecentTransactions" runat="server" AutoGenerateColumns="False" CssClass="txn-table" GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="CreatedAt" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd HH:mm}" />
                            <asp:BoundField DataField="TransactionNumber" HeaderText="Txn Ref" />
                            <asp:TemplateField HeaderText="Type">
                                <ItemTemplate>
                                    <span class='<%# "badge-txn badge-txn-" + Eval("TransactionType").ToString().ToLower() %>'>
                                        <%# Eval("TransactionType") %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Amount">
                                <ItemTemplate>
                                    <span style='<%# GetTransactionStyle(Eval("TransactionType"), Eval("FromAccountId")) %>'>
                                        <%# GetTransactionSign(Eval("TransactionType"), Eval("FromAccountId")) %>&#8377;<%# Eval("Amount", "{0:N2}") %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Remarks" HeaderText="Description" />
                        </Columns>
                        <EmptyDataTemplate>
                            <div style="text-align: center; color: var(--text-secondary); padding: 2rem 0;">
                                <i class="fa-solid fa-receipt" style="font-size: 2rem; margin-bottom: 0.5rem; opacity: 0.5;"></i>
                                <p>No transaction history found on this account.</p>
                            </div>
                        </EmptyDataTemplate>
                    </asp:GridView>
                </div>

                <!-- Alerts & Notifications -->
                <div class="metric-card db-alerts" style="display: flex; flex-direction: column;">
                    <div class="metric-glow"></div>
                    <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; justify-content: space-between;">
                        <div style="display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-bell" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                            <span style="font-family: var(--font-heading); font-weight: 600;">Alerts & Notifications</span>
                        </div>
                        <span class="account-type-badge badge-fd" style="font-size: 0.7rem; padding: 2px 8px;"><asp:Literal ID="litUnreadCount" runat="server">0</asp:Literal> Unread</span>
                    </div>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                    <div style="flex: 1; display: flex; flex-direction: column; justify-content: center;">
                        <asp:Repeater ID="rptNotificationsPreview" runat="server">
                            <ItemTemplate>
                                <div style="padding: 10px 0; border-bottom: 1px solid var(--glass-border); font-size: 0.8rem; line-height: 1.4;">
                                    <p style="color: var(--text-primary); margin-bottom: 2px;"><%# Eval("Message") %></p>
                                    <span style="font-size: 0.7rem; color: var(--text-muted);"><%# Eval("CreatedAt", "{0:yyyy-MM-dd HH:mm}") %></span>
                                </div>
                            </ItemTemplate>
                            <FooterTemplate>
                                <asp:PlaceHolder ID="phNoNotifications" runat="server" Visible='<%# rptNotificationsPreview.Items.Count == 0 %>'>
                                    <div style="text-align: center; padding: 1rem 0; color: var(--text-secondary); font-size: 0.85rem;">
                                        <i class="fa-regular fa-bell-slash" style="font-size: 1.5rem; margin-bottom: 0.5rem; opacity: 0.5;"></i>
                                        <p>No recent alerts.</p>
                                    </div>
                                </asp:PlaceHolder>
                            </FooterTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <!-- Right Sidebar Bottom: Cards, Loans, FDs, and Statements -->
                <div class="db-sidebar-bottom">
                    <!-- Cards Summary -->
                    <div class="metric-card db-card-fixed-section">
                        <div class="metric-glow"></div>
                        <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-credit-card" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                            <span style="font-family: var(--font-heading); font-weight: 600;">Cards Summary</span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <div class="db-fixed-section-content">
                            <asp:Repeater ID="rptCardsSummary" runat="server">
                                <ItemTemplate>
                                    <div style="display: flex; align-items: center; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid var(--glass-border);">
                                        <div>
                                            <span style="font-weight: 600; color: var(--text-primary); font-size: 0.85rem;"><%# Eval("CardType") %> Card</span>
                                            <span style="display: block; font-size: 0.75rem; color: var(--text-muted); font-family: monospace;">xxxx <%# Eval("CardNumber") != null && Eval("CardNumber").ToString().Length > 4 ? Eval("CardNumber").ToString().Substring(Eval("CardNumber").ToString().Length - 4) : (Eval("CardNumber") ?? "N/A") %></span>
                                        </div>
                                        <div style="text-align: right;">
                                            <span class='<%# "account-type-badge badge-" + (Eval("Status") != null && Eval("Status").ToString() == "Active" ? "fd" : "current") %>' style="font-size: 0.7rem; padding: 2px 6px;"><%# Eval("Status") ?? "Inactive" %></span>
                                            <a href="../Customer/Cards.aspx" style="display: block; font-size: 0.75rem; color: var(--accent-primary); text-decoration: none; margin-top: 4px;">Manage Pin</a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                                <FooterTemplate>
                                    <asp:PlaceHolder ID="phNoCards" runat="server" Visible='<%# rptCardsSummary.Items.Count == 0 %>'>
                                        <div style="text-align: center; padding: 1rem 0; color: var(--text-secondary); font-size: 0.85rem;">
                                            <i class="fa-regular fa-credit-card" style="font-size: 1.5rem; margin-bottom: 0.5rem; opacity: 0.5;"></i>
                                            <p>No cards issued on this account.</p>
                                        </div>
                                    </asp:PlaceHolder>
                                </FooterTemplate>
                            </asp:Repeater>
                        </div>
                    </div>

                    <!-- Loans Summary -->
                    <div class="metric-card db-card-fixed-section">
                        <div class="metric-glow"></div>
                        <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-hand-holding-dollar" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                            <span style="font-family: var(--font-heading); font-weight: 600;">Loans Summary</span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <div class="db-fixed-section-content">
                            <asp:Repeater ID="rptLoansSummary" runat="server">
                                <ItemTemplate>
                                    <div style="padding: 10px 0; border-bottom: 1px solid var(--glass-border);">
                                        <div style="display: flex; justify-content: space-between; margin-bottom: 4px;">
                                            <span style="font-weight: 600; color: var(--text-primary); font-size: 0.85rem;">Loan Ref: #<%# Eval("LoanId") %></span>
                                            <span class='<%# "account-type-badge badge-" + (Eval("Status") != null && Eval("Status").ToString() == "Active" ? "fd" : "current") %>' style="font-size: 0.7rem;"><%# Eval("Status") ?? "Pending" %></span>
                                        </div>
                                        <div style="display: flex; justify-content: space-between; font-size: 0.8rem; color: var(--text-secondary); margin-bottom: 6px;">
                                            <span>Remaining: &#8377;<%# Eval("RemainingBalance", "{0:N2}") %></span>
                                            <span>Rate: <%# Eval("InterestRate", "{0:N2}") %>%</span>
                                        </div>
                                        <div style="display: flex; justify-content: space-between; align-items: center;">
                                            <span style="font-size: 0.75rem; color: var(--text-muted);">Next Due: <%# Eval("AppliedDate", "{0:yyyy-MM-dd}") %></span>
                                            <a href="../Customer/Loans.aspx" style="font-size: 0.75rem; color: var(--accent-primary); font-weight: 600; text-decoration: none;">Pay EMI</a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                                <FooterTemplate>
                                    <asp:PlaceHolder ID="phNoLoans" runat="server" Visible='<%# rptLoansSummary.Items.Count == 0 %>'>
                                        <div style="text-align: center; padding: 1rem 0; color: var(--text-secondary); font-size: 0.85rem;">
                                            <i class="fa-solid fa-hand-holding-dollar" style="font-size: 1.5rem; margin-bottom: 0.5rem; opacity: 0.5;"></i>
                                            <p>No active loan contracts found.</p>
                                        </div>
                                    </asp:PlaceHolder>
                                </FooterTemplate>
                            </asp:Repeater>
                        </div>
                    </div>

                    <!-- Fixed Deposit Summary Widget -->
                    <div class="metric-card db-card-fixed-section">
                        <div class="metric-glow"></div>
                        <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-piggy-bank" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                            <span style="font-family: var(--font-heading); font-weight: 600;">Fixed Deposits (FD) Summary</span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <div class="db-fixed-section-content">
                            <asp:Repeater ID="rptFDsSummary" runat="server">
                                <ItemTemplate>
                                    <div style="padding: 10px 0; border-bottom: 1px solid var(--glass-border);">
                                        <div style="display: flex; justify-content: space-between; margin-bottom: 4px;">
                                            <span style="font-weight: 600; color: var(--text-primary); font-size: 0.85rem;">FD Ref: #<%# Eval("FDId") %></span>
                                            <span class='<%# "account-type-badge badge-" + (Eval("Status") != null && Eval("Status").ToString() == "Active" ? "fd" : "current") %>' style="font-size: 0.7rem;"><%# Eval("Status") ?? "Inactive" %></span>
                                        </div>
                                        <div style="display: flex; justify-content: space-between; font-size: 0.8rem; color: var(--text-secondary); margin-bottom: 6px;">
                                            <span>Principal: &#8377;<%# Eval("PrincipalAmount", "{0:N2}") %></span>
                                            <span>Maturity: &#8377;<%# Eval("MaturityAmount", "{0:N2}") %></span>
                                        </div>
                                        <div style="display: flex; justify-content: space-between; align-items: center; font-size: 0.75rem;">
                                            <span style="color: var(--text-muted);">Maturity Date: <%# Eval("MaturityDate", "{0:yyyy-MM-dd}") %></span>
                                            <a href="../Customer/FixedDeposits.aspx" style="color: var(--accent-primary); font-weight: 600; text-decoration: none;">View Details</a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                                <FooterTemplate>
                                    <asp:PlaceHolder ID="phNoFDs" runat="server" Visible='<%# rptFDsSummary.Items.Count == 0 %>'>
                                        <div style="text-align: center; padding: 1rem 0; color: var(--text-secondary); font-size: 0.85rem;">
                                            <i class="fa-solid fa-piggy-bank" style="font-size: 1.5rem; margin-bottom: 0.5rem; opacity: 0.5;"></i>
                                            <p>No active Fixed Deposits found.</p>
                                        </div>
                                    </asp:PlaceHolder>
                                </FooterTemplate>
                            </asp:Repeater>
                        </div>
                    </div>

                    <!-- Statement Downloads -->
                    <div class="metric-card db-card-fixed-section">
                        <div class="metric-glow"></div>
                        <div class="table-panel-title" style="margin-bottom: 0; display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-file-invoice-dollar" style="color: var(--accent-primary); font-size: 1.1rem; filter: drop-shadow(0 0 8px rgba(37, 99, 235, 0.4));"></i>
                            <span style="font-family: var(--font-heading); font-weight: 600;">Statement Downloads</span>
                        </div>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.9rem 0.25rem 1.1rem; border-radius: 2px;" />
                        <div class="db-fixed-section-content" style="display: flex; flex-direction: column; gap: 0.75rem;">
                            <asp:LinkButton ID="btnDownloadMini" runat="server" CssClass="action-btn-dashboard no-loader" data-no-loader="true" style="background: rgba(255,255,255,0.04); border: 1px solid var(--glass-border); color: var(--text-primary); display: flex; align-items: center; justify-content: space-between; font-weight: 500; font-size: 0.85rem;" OnClick="btnDownloadMini_Click">
                                <span><i class="fa-regular fa-file-lines" style="color: var(--accent-primary); margin-right: 8px;"></i> Export Mini Statement</span>
                                <i class="fa-solid fa-download" style="font-size: 0.8rem; opacity: 0.7;"></i>
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnDownloadMonthly" runat="server" CssClass="action-btn-dashboard no-loader" data-no-loader="true" style="background: rgba(255,255,255,0.04); border: 1px solid var(--glass-border); color: var(--text-primary); display: flex; align-items: center; justify-content: space-between; font-weight: 500; font-size: 0.85rem;" OnClick="btnDownloadMonthly_Click">
                                <span><i class="fa-regular fa-file-excel" style="color: var(--accent-success); margin-right: 8px;"></i> Monthly Account Ledger</span>
                                <i class="fa-solid fa-download" style="font-size: 0.8rem; opacity: 0.7;"></i>
                            </asp:LinkButton>
                        </div>
                    </div>
                </div>
            </div>
        </asp:PlaceHolder>

        <!-- FIXED DEPOSIT VIEW (INVESTMENT MODULE) -->
        <asp:PlaceHolder ID="phFDView" runat="server" Visible="false">
            <div class="dashboard-grid" style="grid-template-columns: 1fr;">
                <div class="metric-card">
                    <div class="metric-glow"></div>
                    <div class="card-label">Principal Amount Invested</div>
                    <div class="card-value">
                        <asp:Literal ID="litFDPrincipal" runat="server">&#8377;0.00</asp:Literal>
                    </div>
                    
                    <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 1.5rem; margin-top: 1.5rem; border-top: 1px solid var(--glass-border); padding-top: 1.5rem;">
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Maturity Value</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-success);">
                                <asp:Literal ID="litFDMaturityAmount" runat="server">&#8377;0.00</asp:Literal>
                            </div>
                        </div>
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Yield Rate (APY)</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-gold);">
                                <asp:Literal ID="litFDInterestRate" runat="server">0.0%</asp:Literal>
                            </div>
                        </div>
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Tenure</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--text-primary);">
                                <asp:Literal ID="litFDTenure" runat="server">12 Months</asp:Literal>
                            </div>
                        </div>
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Maturity Date</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--text-secondary);">
                                <asp:Literal ID="litFDMaturityDate" runat="server">2028-12-31</asp:Literal>
                            </div>
                        </div>
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Auto-Renewal</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-primary);">
                                <asp:Literal ID="litFDAutoRenewal" runat="server">Disabled</asp:Literal>
                            </div>
                        </div>
                        <div>
                            <div class="card-label" style="font-size: 0.75rem;">Status</div>
                            <div style="font-size: 1.35rem; font-weight: 700; color: var(--accent-success);">
                                <asp:Literal ID="litFDStatus" runat="server">Active</asp:Literal>
                            </div>
                        </div>
                    </div>

                    <!-- Maturity Progress countdown -->
                    <div class="maturity-progress-container">
                        <div class="progress-label-bar">
                            <span>Maturity Timeline Progress</span>
                            <asp:Literal ID="litFDPercent" runat="server">0% Complete</asp:Literal>
                        </div>
                        <div class="progress-bar-bg">
                            <div class="progress-bar-fill" id="fdProgressFill" runat="server" style="width: 0%;"></div>
                        </div>
                    </div>

                    <!-- Action Safeguard controls -->
                    <div style="margin-top: 2rem; display: flex; align-items: center; justify-content: space-between; background: rgba(239, 68, 68, 0.05); border: 1px solid rgba(239, 68, 68, 0.15); padding: 1.25rem 1.5rem; border-radius: 12px;">
                        <div>
                            <h4 style="color: #fca5a5; font-size: 0.95rem; margin-bottom: 0.25rem;">Withdrawal Restrictions Apply</h4>
                            <p style="color: var(--text-secondary); font-size: 0.8rem; max-width: 600px;">Fixed Deposits are locked investment contracts. Peer-to-peer fund transfers, card withdrawals, and routine transactions are locked. You may terminate the contract early, which will liquidate the balance and payout your principal back to the source account.</p>
                        </div>
                        <asp:Button ID="btnLiquidateFD" runat="server" Text="Liquidate Investment Early" CssClass="action-btn-dashboard action-btn-danger" OnClientClick="return confirm('Are you sure you want to terminate this Fixed Deposit early? Early liquidation will refund only your principal invested amount (&#8377;5,000 min) without full maturity yields.');" OnClick="btnLiquidateFD_Click" />
                    </div>
                </div>
            </div>
        </asp:PlaceHolder>
    </asp:PlaceHolder>

    <!-- PENDING APPLICATION VIEW -->
    <asp:PlaceHolder ID="phPendingApplication" runat="server" Visible="false">
        <div style="max-width: 800px; margin: 2rem auto; min-height: 400px; display: flex; flex-direction: column; justify-content: center;">
            
            <!-- Global alerts specifically for Dashboard errors -->
            <asp:Panel ID="pnlAppError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-exclamation"></i>
                <span><asp:Literal ID="litAppErrorMsg" runat="server"></asp:Literal></span>
            </asp:Panel>
            <asp:Panel ID="pnlAppSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-check"></i>
                <span><asp:Literal ID="litAppSuccessMsg" runat="server"></asp:Literal></span>
            </asp:Panel>

            <div class="metric-card" style="padding: 2.5rem; border-radius: 20px; border: 1px solid var(--glass-border); background: var(--glass-bg); position: relative;">
                <div class="metric-glow" style="background: radial-gradient(circle, rgba(59, 130, 246, 0.15) 0%, transparent 70%); top: -80px; right: -80px; width: 220px; height: 220px;"></div>
                
                <div style="display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 1px solid var(--glass-border); padding-bottom: 1.5rem; margin-bottom: 2rem;">
                    <div>
                        <span style="font-size: 0.75rem; text-transform: uppercase; font-weight: 700; color: var(--accent-primary); letter-spacing: 1px;">Account Opening Application</span>
                        <h2 style="font-size: 1.8rem; font-weight: 700; color: var(--text-primary); margin-top: 4px; font-family: var(--font-heading);">
                            ID: <asp:Literal ID="litAppNumber" runat="server">N/A</asp:Literal>
                        </h2>
                    </div>
                    <div style="text-align: right;">
                        <span style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; font-weight: 600; display: block;">Overall Status</span>
                        <span id="lblOverallStatus" runat="server" class="account-type-badge badge-current" style="font-size: 0.85rem; padding: 6px 12px; border-radius: 6px; font-weight: 700; text-transform: uppercase; display: inline-block; margin-top: 4px;">UNDER REVIEW</span>
                    </div>
                </div>

                <!-- Resubmit Form Section (only visible if rejected) -->
                <asp:Panel ID="pnlRejectionDetails" runat="server" Visible="false" Style="margin-bottom: 2rem; background: rgba(239, 68, 68, 0.08); border: 1px solid rgba(239, 68, 68, 0.2); padding: 1.5rem; border-radius: 12px;">
                    <h3 style="font-size: 1.05rem; font-weight: 600; color: #fca5a5; margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-triangle-exclamation"></i>
                        <span>Application Rejected</span>
                    </h3>
                    <p style="font-size: 0.88rem; color: var(--text-secondary); line-height: 1.6; margin-bottom: 1rem;">
                        Reason: <strong style="color: var(--text-primary);"><asp:Literal ID="litRejectionReason" runat="server"></asp:Literal></strong>
                    </p>
                    <p style="font-size: 0.82rem; color: var(--text-muted); margin-bottom: 1.25rem;">
                        Please verify your document numbers below and submit updates to request re-review.
                    </p>
                    
                    <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1rem;">
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:4px;">PAN Number *</label>
                            <asp:TextBox ID="txtResubmitPan" runat="server" CssClass="form-control-custom" placeholder="PAN Number (10 characters)" MaxLength="10"></asp:TextBox>
                        </div>
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:4px;">Aadhaar Number *</label>
                            <asp:TextBox ID="txtResubmitAadhaar" runat="server" CssClass="form-control-custom" placeholder="Aadhaar Number (12 digits)" MaxLength="12"></asp:TextBox>
                        </div>
                    </div>
                    <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:4px;">Driving Licence Number (Optional)</label>
                            <asp:TextBox ID="txtResubmitDL" runat="server" CssClass="form-control-custom" placeholder="Driving Licence Number"></asp:TextBox>
                        </div>
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:4px;">Passport Number (Optional)</label>
                            <asp:TextBox ID="txtResubmitPassport" runat="server" CssClass="form-control-custom" placeholder="Passport Number"></asp:TextBox>
                        </div>
                    </div>
                    
                    <asp:Button ID="btnResubmitApplication" runat="server" Text="Update & Resubmit Application" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; margin-top: 0; background: linear-gradient(135deg, #10b981, #059669); border: none;" OnClick="btnResubmitApplication_Click" />
                </asp:Panel>

                <div style="display: grid; grid-template-columns: 1.5fr 1fr; gap: 3rem;">
                    <!-- Left: Progress steps -->
                    <div>
                        <h3 style="font-size: 1.1rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.5rem; font-family: var(--font-heading);">Application Progress</h3>
                        <div style="display: flex; flex-direction: column; gap: 1.5rem; position: relative; padding-left: 2rem;">
                            <!-- Vertical line connecting nodes -->
                            <div style="position: absolute; top: 10px; bottom: 10px; left: 10px; width: 2px; background: var(--glass-border); z-index: 1;"></div>
                            
                            <!-- Step 1: Submission -->
                            <div style="position: relative; z-index: 2;">
                                <div style="position: absolute; left: -26px; top: 2px; width: 14px; height: 14px; border-radius: 50%; background: var(--accent-success); border: 3px solid #0f172a; box-shadow: 0 0 10px rgba(16, 185, 129, 0.4);"></div>
                                <div style="font-size: 0.95rem; font-weight: 600; color: var(--text-primary);">Application Submitted</div>
                                <div style="font-size: 0.8rem; color: var(--text-muted); margin-top: 2px;">Your details were securely recorded on <asp:Literal ID="litAppSubDate" runat="server">N/A</asp:Literal></div>
                            </div>
                            
                            <!-- Step 2: KYC -->
                            <div style="position: relative; z-index: 2;">
                                <div id="divKycStepNode" runat="server" style="position: absolute; left: -26px; top: 2px; width: 14px; height: 14px; border-radius: 50%; background: var(--text-muted); border: 3px solid #0f172a;"></div>
                                <div style="font-size: 0.95rem; font-weight: 600; color: var(--text-primary); display: flex; align-items: center; gap: 8px;">
                                    <span>KYC Verification</span>
                                    <span id="lblKycProgressBadge" runat="server" class="priority-badge priority-normal" style="font-size: 0.65rem;">Under Review</span>
                                </div>
                                <div style="font-size: 0.8rem; color: var(--text-muted); margin-top: 2px;">Verification of identity documents and registry database match checks.</div>
                            </div>
                            
                            <!-- Step 3: Account Approval -->
                            <div style="position: relative; z-index: 2;">
                                <div id="divAccStepNode" runat="server" style="position: absolute; left: -26px; top: 2px; width: 14px; height: 14px; border-radius: 50%; background: var(--text-muted); border: 3px solid #0f172a;"></div>
                                <div style="font-size: 0.95rem; font-weight: 600; color: var(--text-primary); display: flex; align-items: center; gap: 8px;">
                                    <span>Account Approval</span>
                                    <span id="lblAccProgressBadge" runat="server" class="priority-badge priority-normal" style="font-size: 0.65rem;">Waiting for KYC</span>
                                </div>
                                <div style="font-size: 0.8rem; color: var(--text-muted); margin-top: 2px;">Final bank underwriting and credit allocation review.</div>
                            </div>
                        </div>
                    </div>
                    
                    <!-- Right: Info Details -->
                    <div style="border-left: 1px solid var(--glass-border); padding-left: 2rem;">
                        <h3 style="font-size: 1.1rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.5rem; font-family: var(--font-heading);">Application Summary</h3>
                        
                        <div style="margin-bottom: 1.25rem;">
                            <span style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; font-weight: 600; display: block;">Requested Account Type</span>
                            <span style="font-size: 1rem; font-weight: 600; color: var(--text-primary);"><asp:Literal ID="litAppAccType" runat="server">Savings Account</asp:Literal></span>
                        </div>
                        
                        <div style="margin-bottom: 1.25rem;">
                            <span style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; font-weight: 600; display: block;">Initial Deposit Request</span>
                            <span style="font-size: 1rem; font-weight: 600; color: var(--accent-success);"><asp:Literal ID="litAppDeposit" runat="server">&#8377;100.00</asp:Literal></span>
                        </div>
                        
                        <div style="margin-bottom: 1.25rem;">
                            <span style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; font-weight: 600; display: block;">PAN Document</span>
                            <span style="font-size: 0.95rem; font-family: monospace; color: var(--text-primary);"><asp:Literal ID="litAppPAN" runat="server">N/A</asp:Literal></span>
                        </div>
                        
                        <div>
                            <span style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; font-weight: 600; display: block;">Aadhaar Document</span>
                            <span style="font-size: 0.95rem; font-family: monospace; color: var(--text-primary);"><asp:Literal ID="litAppAadhaar" runat="server">N/A</asp:Literal></span>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </asp:PlaceHolder>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
</asp:Content>
