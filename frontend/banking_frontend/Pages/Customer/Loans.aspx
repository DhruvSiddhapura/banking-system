<%@ Page Title="Loan Workspace" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Loans.aspx.cs" Inherits="banking_frontend.Customer.Loans" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Loans.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <asp:UpdatePanel ID="updLoansWorkspace" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- 1. Page Header -->
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
                <div>
                    <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Loan Workspace</h1>
                    <p style="color: var(--text-secondary); font-size: 0.95rem;">Review loan portfolios, process EMI payments, or request new financial facilities.</p>
                </div>
                <div style="display: flex; gap: 1rem; align-items: center;">
                    <asp:Button ID="btnOpenApplyModal" runat="server" Text="+ Apply for Loan" CssClass="btn-auth-submit" style="padding: 8px 18px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClientClick="return openApplyLoanModal();" />
                    <span class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-hand-holding-dollar" style="color: var(--accent-primary); margin-right: 6px;"></i>Credit Active</span>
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

            <!-- Empty State View -->
            <asp:Panel ID="pnlEmptyState" runat="server" Visible="false" style="text-align: center; padding: 3rem; background: var(--glass-bg); border: 1px solid var(--glass-border); border-radius: 16px; margin-top: 1.5rem;">
                <i class="fa-solid fa-building-columns" style="font-size: 3.5rem; color: var(--text-muted); margin-bottom: 1.25rem;"></i>
                <h3 style="color: var(--text-primary); font-size: 1.25rem; margin-bottom: 0.5rem;">No Active Loans</h3>
                <p style="color: var(--text-secondary); font-size: 0.9rem; margin-bottom: 1.5rem;">You do not have any credit lines or loan accounts active right now. Apply for a personal or vehicle loan facility below.</p>
                <asp:Button ID="btnOpenApplyModalEmpty" runat="server" Text="Apply for New Loan" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); margin: 0 auto; cursor: pointer;" OnClientClick="return openApplyLoanModal();" />
            </asp:Panel>

            <asp:Panel ID="pnlLoansWorkspace" runat="server">
                <!-- 1. My Loans (Loan Selector Deck) -->
                <div class="loans-selector-grid">
                    <asp:Repeater ID="rptLoans" runat="server" OnItemCommand="rptLoans_ItemCommand">
                        <ItemTemplate>
                            <div class='<%# "loan-selector-card " + (Eval("IsSelected").ToString() == "True" ? "selected-card" : "") %>' onclick="this.querySelector('.select-loan-trigger').click();">
                                <div>
                                    <div style="display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:0.75rem;">
                                        <span class='<%# "account-type-badge " + (Eval("LoanType").ToString().Contains("Vehicle") ? "badge-current" : Eval("LoanType").ToString().Contains("Education") ? "badge-fd" : "badge-savings") %>' style="font-size:0.65rem; padding: 2px 6px;">
                                            <%# Eval("LoanType") %>
                                        </span>
                                        <span class='<%# Eval("Status").ToString() == "Approved" || Eval("Status").ToString() == "Active" ? "account-type-badge badge-fd" : Eval("Status").ToString() == "Rejected" ? "account-type-badge badge-danger" : "account-type-badge badge-current" %>' style="font-size:0.65rem; padding: 2px 6px;">
                                            <%# Eval("Status") %>
                                        </span>
                                    </div>
                                    <h3 style="font-size:0.75rem; color:var(--text-secondary); font-weight:600; text-transform:uppercase; letter-spacing:0.5px; margin-bottom:4px;">
                                        Loan ID: LN-<%# Eval("LoanId").ToString().PadLeft(6, '0') %>
                                    </h3>
                                    <div style="font-size:1.4rem; font-weight:700; color:var(--text-primary); margin-bottom:8px;">
                                        &#x20B9;<%# Eval("RemainingBalance", "{0:N0}") %> <span style="font-size:0.75rem; font-weight:500; color:var(--text-secondary);">outstanding</span>
                                    </div>
                                </div>
                                <div style="display:flex; justify-content:space-between; border-top: 1px solid var(--glass-border); padding-top:0.75rem; font-size:0.78rem; color:var(--text-secondary);">
                                    <span>EMI: <strong>&#x20B9;<%# Eval("MonthlyEMI", "{0:N2}") %></strong>/mo</span>
                                    <span style="font-weight:600; color:var(--accent-primary);">View details &rarr;</span>
                                </div>

                                <!-- Invisible selection trigger LinkButton -->
                                <asp:LinkButton ID="btnSelect" runat="server" CssClass="select-loan-trigger" style="display:none;" CommandName="SelectLoan" CommandArgument='<%# Eval("LoanId") %>' />
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>

                <!-- Selected Loan details workspace (Sections 2-4) -->
                <div class="loan-details-workspace">
                    <h2 style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                        <i class="fa-solid fa-circle-info" style="color: var(--accent-primary);"></i>
                        <span>Selected Loan Workspace Details</span>
                    </h2>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.75rem;">Modify metadata configurations or process payments on the active selected loan context.</p>

                    <!-- 1. APPROVED / ACTIVE VIEW -->
                    <asp:Panel ID="pnlActiveLoanView" runat="server">
                        <div class="loan-details-grid">
                            <!-- 2. Selected Loan Details -->
                            <div class="loan-section-box">
                                <h3 class="loan-section-title"><i class="fa-solid fa-folder-open"></i> Loan Portfolio</h3>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Loan ID</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelLoanId" runat="server">N/A</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Loan Type</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelLoanType" runat="server">N/A</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Status</span>
                                    <span class="loan-data-value" style="color: var(--accent-success);"><asp:Literal ID="litSelStatus" runat="server">Approved</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Original Principal</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelOriginal" runat="server">&#x20B9;0.00</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Remaining Balance</span>
                                    <span class="loan-data-value" style="color: var(--accent-danger);"><asp:Literal ID="litSelRemaining" runat="server">&#x20B9;0.00</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Interest Rate</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelRate" runat="server">0.00%</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Calculated EMI</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelEMI" runat="server">&#x20B9;0.00</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Start Date</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelStart" runat="server">N/A</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">End Date</span>
                                    <span class="loan-data-value"><asp:Literal ID="litSelEnd" runat="server">N/A</asp:Literal></span>
                                </div>

                                <!-- Visual Progress Bar -->
                                <div class="progress-indicator-container">
                                    <div style="display:flex; justify-content:space-between; font-size:0.75rem; margin-bottom:4px;">
                                        <span style="color:var(--text-secondary);">Paid: <strong style="color:var(--accent-success);"><asp:Literal ID="litProgressPercent" runat="server">0%</asp:Literal></strong></span>
                                        <span style="color:var(--text-secondary);">Remaining: <strong style="color:var(--accent-primary);"><asp:Literal ID="litProgressRemaining" runat="server">100%</asp:Literal></strong></span>
                                    </div>
                                    <div class="progress-bar-track">
                                        <asp:Literal ID="litProgressBarFill" runat="server"></asp:Literal>
                                    </div>
                                </div>

                                <!-- Pay EMI Trigger Button -->
                                <div style="margin-top: 1.5rem; display: flex; justify-content: flex-end;">
                                    <asp:Button ID="btnOpenPayEmiModal" runat="server" Text="Pay EMI" CssClass="btn-auth-submit" style="padding: 8px 20px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClientClick="return openPayEmiModal();" />
                                </div>
                            </div>

                            <!-- 3. EMI Information (Read-only status card) -->
                            <div class="loan-section-box">
                                <h3 class="loan-section-title"><i class="fa-solid fa-clock-rotate-left"></i> EMI Schedule Info</h3>
                                <div class="loan-data-row">
                                    <div>
                                        <span class="loan-data-label" style="display:block; font-size:0.75rem; text-transform:uppercase;">Next Installment Due</span>
                                        <strong style="font-size: 1.5rem; color: var(--text-primary);"><asp:Literal ID="litNextEMIAmount" runat="server">&#x20B9;0.00</asp:Literal></strong>
                                    </div>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Payment Due Date</span>
                                    <span class="loan-data-value" style="color: var(--accent-primary);"><asp:Literal ID="litNextDueDate" runat="server">N/A</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Remaining Installments</span>
                                    <span class="loan-data-value"><asp:Literal ID="litRemainingInstallments" runat="server">0</asp:Literal></span>
                                </div>
                                <div class="loan-data-row">
                                    <span class="loan-data-label">Last EMI Paid Date</span>
                                    <span class="loan-data-value"><asp:Literal ID="litLastEMIPaid" runat="server">None</asp:Literal></span>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>

                    <!-- 2. PENDING VIEW (APPLIED STATUS) -->
                    <asp:Panel ID="pnlPendingLoanView" runat="server" Visible="false">
                        <div style="background: rgba(255, 255, 255, 0.02); border: 4px solid var(--accent-warning); border-radius: 12px; padding: 2.5rem; text-align: center; margin-top: 1.5rem;">
                            <i class="fa-solid fa-hourglass-half" style="font-size: 3rem; color: var(--accent-warning); margin-bottom: 1.25rem;"></i>
                            <h3 style="color: var(--text-primary); font-size: 1.35rem; font-weight: 600; margin-bottom: 0.75rem;">Loan Approval Pending</h3>
                            <p style="color: var(--text-secondary); font-size: 0.95rem; max-width: 500px; margin: 0 auto; line-height: 1.5;">
                                <asp:Literal ID="litPendingMsg" runat="server">Your loan application is currently under review by the administrator. Once approved, the details and EMI schedules will be shown here.</asp:Literal>
                            </p>
                        </div>
                    </asp:Panel>

                    <!-- 3. REJECTED VIEW -->
                    <asp:Panel ID="pnlRejectedLoanView" runat="server" Visible="false">
                        <div style="background: rgba(255, 255, 255, 0.02); border: 4px solid var(--accent-danger); border-radius: 12px; padding: 2.5rem; text-align: center; margin-top: 1.5rem;">
                            <i class="fa-solid fa-circle-xmark" style="font-size: 3rem; color: var(--accent-danger); margin-bottom: 1.25rem;"></i>
                            <h3 style="color: var(--text-primary); font-size: 1.35rem; font-weight: 600; margin-bottom: 0.75rem;">Loan Request Rejected</h3>
                            <p style="color: var(--text-secondary); font-size: 0.95rem; max-width: 500px; margin: 0 auto; line-height: 1.5;">
                                <asp:Literal ID="litRejectedMsg" runat="server">This loan request has been rejected by the administrator.</asp:Literal>
                            </p>
                        </div>
                    </asp:Panel>
                </div>
            </asp:Panel>
        </ContentTemplate>
    </asp:UpdatePanel>

    <!-- Pay EMI Modal Dialogue Box -->
    <asp:Panel ID="pnlPayEmiModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 520px; box-shadow: var(--shadow-lg); position: relative; overflow: visible;">
            <asp:UpdatePanel ID="updPayEmiModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <!-- Close Button -->
                    <button type="button" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closePayEmiModal();">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-cash-register" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                        <span>Make EMI Repayment</span>
                    </h3>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Process installment repayment for your active loan using a checking or savings account.</p>
                    
                    <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.75rem; color: var(--text-muted); display: block; margin-bottom: 6px; font-weight: 600; text-transform: uppercase;">Funding Asset Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlFundingAccount" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvPayEmiFundingAccount" runat="server" 
                                ValidationGroup="PayEmiGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>
                        <div class="form-group-custom" style="margin-bottom: 0;">
                            <label style="font-size: 0.75rem; color: var(--text-muted); display: block; margin-bottom: 6px; font-weight: 600; text-transform: uppercase;">Repayment Amount (&#x20B9;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-dollar-sign input-icon"></i>
                                <asp:TextBox ID="txtPayEMIAmount" runat="server" CssClass="form-control-custom" placeholder="e.g. 275.00" ClientIDMode="Static"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvPayEMIAmount" runat="server" 
                                ControlToValidate="txtPayEMIAmount" 
                                ErrorMessage="Repayment amount is required." 
                                Display="Dynamic" 
                                CssClass="error-message" 
                                EnableClientScript="false" 
                                ValidationGroup="PayEmiGroup" />
                            <asp:RegularExpressionValidator ID="revPayEMIAmount" runat="server" 
                                ControlToValidate="txtPayEMIAmount" 
                                ValidationExpression="^\d+(\.\d{1,2})?$" 
                                ErrorMessage="Please enter a valid positive monetary amount." 
                                Display="Dynamic" 
                                CssClass="error-message" 
                                EnableClientScript="false" 
                                ValidationGroup="PayEmiGroup" />
                            <asp:CustomValidator ID="cvPayEMIAmount" runat="server" 
                                ValidationGroup="PayEmiGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>
                        <asp:CustomValidator ID="cvPayEmiGeneralError" runat="server" 
                            ValidationGroup="PayEmiGroup" 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <!-- Action buttons -->
                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <button type="button" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" onclick="closePayEmiModal();">Cancel</button>
                        <asp:Button ID="btnPayEMI" runat="server" Text="Pay EMI" CssClass="btn-auth-submit" ClientIDMode="Static" ValidationGroup="PayEmiGroup" data-no-loader="true" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClick="btnPayEMI_Click" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>

    <!-- Apply for New Loan Modal Dialogue Box -->
    <asp:Panel ID="pnlApplyLoanModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 520px; box-shadow: var(--shadow-lg); position: relative; overflow: visible;">
            <asp:UpdatePanel ID="updApplyLoanModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <!-- Close Button -->
                    <button type="button" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeApplyLoanModal();">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-hand-holding-dollar" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                        <span>Apply for New Loan Facility</span>
                    </h3>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Instantly request secondary consumer loan agreements connected directly to your credit rating.</p>
                    
                    <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <!-- Facility Classification -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Facility Classification</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-layer-group input-icon"></i>
                                <uc:DropDown ID="ddlApplyType" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvApplyType" runat="server" 
                                ValidationGroup="ApplyLoanGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Required Principal Amount (₹) -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Required Principal Amount (&#x20B9;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-dollar-sign input-icon"></i>
                                <asp:TextBox ID="txtApplyAmount" runat="server" CssClass="form-control-custom" placeholder="e.g. 50000" Text="10000" ClientIDMode="Static" onkeyup="updateLiveLoanCalculator();" autocomplete="off"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvApplyAmount" runat="server" 
                                ControlToValidate="txtApplyAmount" 
                                ErrorMessage="Principal loan amount is required." 
                                Display="Dynamic" 
                                CssClass="error-message" 
                                EnableClientScript="false" 
                                ValidationGroup="ApplyLoanGroup"></asp:RequiredFieldValidator>
                            <asp:RegularExpressionValidator ID="revApplyAmount" runat="server" 
                                ControlToValidate="txtApplyAmount" 
                                ValidationExpression="^\d+(\.\d{1,2})?$" 
                                ErrorMessage="Please enter a valid positive monetary amount (e.g. 10000 or 50000.00)." 
                                Display="Dynamic" 
                                CssClass="error-message" 
                                EnableClientScript="false" 
                                ValidationGroup="ApplyLoanGroup"></asp:RegularExpressionValidator>
                            <asp:CustomValidator ID="cvApplyAmount" runat="server" 
                                ValidationGroup="ApplyLoanGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Tenure Period -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Tenure Period</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-calendar-days input-icon"></i>
                                <uc:DropDown ID="ddlApplyTenure" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvApplyTenure" runat="server" 
                                ValidationGroup="ApplyLoanGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Target Disbursement Account -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Disbursement Destination Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlApplyDisbursementAccount" runat="server" />
                            </div>
                            <asp:CustomValidator ID="cvApplyDisbursementAccount" runat="server" 
                                ValidationGroup="ApplyLoanGroup" 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:CustomValidator>
                        </div>

                        <!-- Live EMI & Rate Calculation Preview Card -->
                        <div class="live-preview-fd" style="margin-top:0.25rem; display:flex; justify-content:space-between; background:rgba(37,99,235,0.06); border:1px solid rgba(37,99,235,0.2); border-radius:10px; padding:12px 16px;">
                            <div>
                                <span style="color:var(--text-secondary); font-size:0.75rem; display:block; font-weight:600;">INTEREST RATE</span>
                                <strong id="spanLiveLoanRate" style="color:var(--accent-primary); font-size:0.95rem;">10.50% p.a.</strong>
                            </div>
                            <div style="text-align:right;">
                                <span style="color:var(--text-secondary); font-size:0.75rem; display:block; font-weight:600;">ESTIMATED MONTHLY EMI</span>
                                <strong id="spanLiveLoanEMI" style="color:var(--accent-primary); font-size:1.15rem;">&#x20B9;0.00/mo</strong>
                            </div>
                        </div>

                        <asp:CustomValidator ID="cvApplyGeneralError" runat="server" 
                            ValidationGroup="ApplyLoanGroup" 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <!-- Submit Action -->
                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <button type="button" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" onclick="closeApplyLoanModal();">Cancel</button>
                        <asp:Button ID="btnApplyLoan" runat="server" Text="Submit Application" CssClass="btn-auth-submit" ClientIDMode="Static" ValidationGroup="ApplyLoanGroup" data-no-loader="true" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClick="btnApplyLoan_Click" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>

    <!-- Loan Regulatory Guidelines -->
    <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
        <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-exclamation" style="color: var(--accent-primary);"></i> Regulatory Credit Disclosures</h4>
        <ul style="padding-left: 1.25rem; line-height: 1.6;">
            <li><strong>Repayment Default:</strong> Failure to service EMI schedules within 5 working days of the due date will initiate recovery proceedings on the linked funding account.</li>
            <li>All applications are logged instantly and subject to administrative credit audits prior to payout approvals.</li>
            <li>Early closures or overpayments are supported without processing fees. Set custom amounts inside the <strong>Pay EMI</strong> form to accelerate amortization.</li>
        </ul>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        function openApplyLoanModal() {
            if (typeof Page_BlockSubmit !== 'undefined') {
                Page_BlockSubmit = false;
            }
            var modal = document.getElementById('pnlApplyLoanModal');
            if (modal) {
                modal.style.display = 'flex';
            }
            updateLiveLoanCalculator();
            return false;
        }

        function closeApplyLoanModal() {
            var modal = document.getElementById('pnlApplyLoanModal');
            if (modal) {
                modal.style.display = 'none';
            }
            return false;
        }

        function openPayEmiModal() {
            if (typeof Page_BlockSubmit !== 'undefined') {
                Page_BlockSubmit = false;
            }
            var modal = document.getElementById('pnlPayEmiModal');
            if (modal) {
                modal.style.display = 'flex';
            }
            return false;
        }

        function closePayEmiModal() {
            var modal = document.getElementById('pnlPayEmiModal');
            if (modal) {
                modal.style.display = 'none';
            }
            return false;
        }

        function updateLiveLoanCalculator() {
            var amountInput = document.getElementById("txtApplyAmount");
            var typeInput = document.querySelector('[id$="ddlApplyType_internalDropdown"]') || document.getElementById("ddlApplyType_internalDropdown") || document.getElementById("ddlApplyType");
            var tenureInput = document.querySelector('[id$="ddlApplyTenure_internalDropdown"]') || document.getElementById("ddlApplyTenure_internalDropdown") || document.getElementById("ddlApplyTenure");

            if (!amountInput) return;

            var amount = parseFloat(amountInput.value);
            var type = typeInput ? typeInput.value : "Personal";
            var tenure = tenureInput ? (parseInt(tenureInput.value) || 12) : 12;

            var rate = 10.50;
            if (type === "Vehicle") rate = 8.50;
            else if (type === "Education") rate = 6.00;

            var spanRate = document.getElementById("spanLiveLoanRate");
            var spanEMI = document.getElementById("spanLiveLoanEMI");

            if (spanRate) spanRate.innerText = rate.toFixed(2) + "% p.a.";

            if (!isNaN(amount) && amount > 0 && tenure > 0) {
                var totalInterest = amount * rate * (tenure / 12.0) / 100.0;
                var totalDebt = amount + totalInterest;
                var emi = totalDebt / tenure;
                if (spanEMI) {
                    spanEMI.innerText = "\u20B9" + emi.toLocaleString(undefined, {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    }) + "/mo";
                }
            } else {
                if (spanEMI) spanEMI.innerText = "\u20B90.00/mo";
            }
        }

        function bindLoanChangeListeners() {
            var typeInput = document.querySelector('[id$="ddlApplyType_internalDropdown"]') || document.getElementById("ddlApplyType_internalDropdown") || document.getElementById("ddlApplyType");
            var tenureInput = document.querySelector('[id$="ddlApplyTenure_internalDropdown"]') || document.getElementById("ddlApplyTenure_internalDropdown") || document.getElementById("ddlApplyTenure");

            if (typeInput) {
                typeInput.removeEventListener("change", updateLiveLoanCalculator);
                typeInput.addEventListener("change", updateLiveLoanCalculator);
            }
            if (tenureInput) {
                tenureInput.removeEventListener("change", updateLiveLoanCalculator);
                tenureInput.addEventListener("change", updateLiveLoanCalculator);
            }
        }

        window.addEventListener("load", function() {
            bindLoanChangeListeners();
            updateLiveLoanCalculator();
        });

        if (window.Sys && window.Sys.WebForms) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function() {
                bindLoanChangeListeners();
                updateLiveLoanCalculator();
            });
        }
    </script>
</asp:Content>
