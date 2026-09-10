<%@ Page Title="Card Management" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Cards.aspx.cs" Inherits="banking_frontend.Customer.Cards" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Cards.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <!-- 1. Page Header -->
    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
        <div>
            <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Card Management</h1>
            <p style="color: var(--text-secondary); font-size: 0.95rem;">Configure and secure your debit and virtual cards.</p>
        </div>
        <div>
            <span class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-credit-card" style="color: var(--accent-primary); margin-right: 6px;"></i>Card Security Active</span>
        </div>
    </div>

    <!-- Warnings for FD Accounts -->
    <asp:Panel ID="pnlLockedWarning" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
        <i class="fa-solid fa-circle-exclamation" style="font-size: 1.25rem;"></i>
        <div>
            <h4 style="font-weight: 600; margin-bottom: 2px;">Cards Unavailable</h4>
            <span>Fixed Deposit accounts do not support debit or virtual card features. Please switch to a Checking or Savings account context above.</span>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlCardsContent" runat="server">
        <!-- Success/Error alerts -->
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
            <i class="fa-solid fa-circle-check"></i>
            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
        </asp:Panel>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- Empty State (No Cards registered yet) -->
        <asp:Panel ID="pnlEmptyState" runat="server" Visible="false" style="text-align: center; padding: 3rem; background: var(--glass-bg); border: 1px solid var(--glass-border); border-radius: 16px; margin-top: 1.5rem;">
            <i class="fa-solid fa-credit-card" style="font-size: 3.5rem; color: var(--text-muted); margin-bottom: 1.25rem;"></i>
            <h3 style="color: var(--text-primary); font-size: 1.25rem; margin-bottom: 0.5rem;">No Cards Found</h3>
            <p style="color: var(--text-secondary); font-size: 0.9rem; margin-bottom: 1.5rem;">Request your first debit or virtual payment card securely connected to your checkings or savings.</p>
        </asp:Panel>

        <asp:Panel ID="pnlCardsWorkspace" runat="server">
            <!-- 1. My Cards (Card Selector Deck) -->
            <div class="cards-selector-grid">
                <asp:Repeater ID="rptCards" runat="server" OnItemCommand="rptCards_ItemCommand">
                    <ItemTemplate>
                        <div class='<%# "plastic-card-selector " + (Eval("CardType").ToString() == "Credit Card" ? "credit-card-style " : "debit-card-style ") + (Eval("IsSelected").ToString() == "True" ? "selected-card " : "") + (Eval("Status").ToString() == "Blocked" ? "blocked-card" : "") %>' onclick="this.querySelector('.select-card-trigger').click();">
                            <div>
                                <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1.25rem;">
                                    <div>
                                        <span style="font-size: 0.75rem; font-weight: 600; color: rgba(255, 255, 255, 0.85); letter-spacing: 0.5px; text-transform: uppercase;">
                                            <%# Eval("CardType") %>
                                        </span>
                                    </div>
                                    <div class="card-chip-glowing"></div>
                                </div>
                                <div style="font-size: 1.25rem; font-family: monospace; letter-spacing: 2px; color: #ffffff; margin-bottom: 1.25rem;">
                                    <%# Eval("CardNumberMasked") %>
                                </div>
                            </div>
                            <div style="display: flex; justify-content: space-between; align-items: flex-end; font-size: 0.75rem; color: rgba(255,255,255,0.85);">
                                <div>
                                    <span style="display:block; font-size: 0.6rem; color: rgba(255,255,255,0.5); text-transform: uppercase;">Holder</span>
                                    <span style="font-weight: 600; color: #ffffff;"><%# Eval("CardHolderName") %></span>
                                </div>
                                <div style="text-align: right;">
                                    <span style="display:block; font-size: 0.6rem; color: rgba(255,255,255,0.5); text-transform: uppercase;">Expiry</span>
                                    <span style="font-weight: 600; color: #ffffff;"><%# Eval("ExpiryDate", "{0:MM/yy}") %></span>
                                </div>
                            </div>
                            
                            <!-- Hidden trigger button for selection -->
                            <asp:LinkButton ID="btnSelect" runat="server" CssClass="select-card-trigger" style="display:none;" CommandName="SelectCard" CommandArgument='<%# Eval("CardId") %>' />
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <!-- Detailed Workspace (Sections 2-4) -->
            <div class="card-details-workspace">
                <h2 style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                    <i class="fa-solid fa-address-card" style="color: var(--accent-primary);"></i>
                    <span>Selected Card details</span>
                </h2>
                <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.75rem;">Modify metadata configurations or toggle security actions for the selected card context.</p>

                <div class="details-grid-cards">
                    <!-- 2. Selected Card Details -->
                    <div class="details-section-box-card">
                        <h3 class="details-section-title-card"><i class="fa-solid fa-circle-info"></i> Card Profile</h3>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Card Number</span>
                            <span class="details-data-value-card">
                                <asp:Literal ID="litSelCardNum" runat="server">N/A</asp:Literal>
                                <asp:LinkButton ID="lnkRevealDetails" runat="server" OnClick="lnkRevealDetails_Click" style="font-size:0.75rem; color:var(--accent-primary); margin-left:8px;" ToolTip="Reveal Details"><i class="fa-solid fa-eye"></i> Reveal</asp:LinkButton>
                            </span>
                        </div>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Card Type</span>
                            <span class="details-data-value-card"><asp:Literal ID="litSelCardType" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Linked Account</span>
                            <span class="details-data-value-card"><asp:Literal ID="litSelLinkedAccount" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Cardholder Name</span>
                            <span class="details-data-value-card"><asp:Literal ID="litSelCardHolder" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Expiry Date</span>
                            <span class="details-data-value-card"><asp:Literal ID="litSelExpiry" runat="server">N/A</asp:Literal></span>
                        </div>
                        <div class="details-data-row-card">
                            <span class="details-data-label-card">Status</span>
                            <span class="details-data-value-card"><asp:Literal ID="litSelStatus" runat="server">N/A</asp:Literal></span>
                        </div>
                        <asp:PlaceHolder ID="phDebitDetailsOnly" runat="server">
                            <div class="details-data-row-card">
                                <span class="details-data-label-card">Daily Withdrawal Limit</span>
                                <span class="details-data-value-card" style="color: var(--accent-success);"><asp:Literal ID="litSelLimit" runat="server">$0.00</asp:Literal></span>
                            </div>
                        </asp:PlaceHolder>

                        <asp:Panel ID="pnlCreditCardDetails" runat="server" Visible="false">
                            <div class="details-data-row-card">
                                <span class="details-data-label-card">Credit Limit</span>
                                <span class="details-data-value-card"><asp:Literal ID="litSelCreditLimit" runat="server">$0.00</asp:Literal></span>
                            </div>
                            <div class="details-data-row-card">
                                <span class="details-data-label-card">Outstanding Balance</span>
                                <span class="details-data-value-card" style="color: var(--accent-danger);"><asp:Literal ID="litSelOutstanding" runat="server">$0.00</asp:Literal></span>
                            </div>
                            <div class="details-data-row-card">
                                <span class="details-data-label-card">Available Credit</span>
                                <span class="details-data-value-card" style="color: var(--accent-success);"><asp:Literal ID="litSelAvailableCredit" runat="server">$0.00</asp:Literal></span>
                            </div>
                        </asp:Panel>

                        <!-- Reveal Password Section -->
                        <div id="divRevealSection" runat="server" visible="false" style="margin-top: 1rem; padding: 1rem; background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); border-radius: 8px;">
                            <label style="font-size: 0.72rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight:600; text-transform:uppercase;">Confirm Password to Reveal</label>
                            <div style="display: flex; gap: 0.5rem;">
                                <asp:TextBox ID="txtRevealPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Password" style="flex: 1; padding: 8px; font-size: 0.9rem; margin-bottom: 0;"></asp:TextBox>
                                <asp:Button ID="btnVerifyReveal" runat="server" Text="Reveal" CssClass="btn-auth-submit" style="padding: 8px 16px; margin: 0; width: auto;" OnClick="btnVerifyReveal_Click" ValidationGroup="RevealGroup" formnovalidate="formnovalidate" />
                            </div>
                            <asp:RequiredFieldValidator ID="rfvRevealPassword" runat="server" 
                                ControlToValidate="txtRevealPassword" 
                                ValidationGroup="RevealGroup"
                                ErrorMessage="Password is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                            <asp:Label ID="lblRevealError" runat="server" ForeColor="#ef4444" style="font-size:0.75rem; display:block; margin-top:0.25rem;" Visible="false"></asp:Label>
                        </div>
                        <div id="divRevealedDetails" runat="server" visible="false" style="margin-top: 1rem; padding: 1.25rem; background: rgba(16, 185, 129, 0.05); border: 1px solid rgba(16, 185, 129, 0.2); border-radius: 8px; text-align: center;">
                            <div style="font-size: 1.2rem; font-family: monospace; letter-spacing: 2px; color: var(--accent-success); margin-bottom: 0.4rem; font-weight: bold;">
                                <asp:Literal ID="litRevealedCardNo" runat="server"></asp:Literal>
                            </div>
                            <div style="font-size: 0.88rem; color: var(--text-primary); font-weight: 600;">
                                <asp:Literal ID="litRevealedCvv" runat="server"></asp:Literal>
                            </div>
                        </div>
                    </div>

                    <!-- 3. Card Controls -->
                    <div class="details-section-box-card" style="display: flex; flex-direction: column; justify-content: space-between;">
                        <div>
                            <h3 class="details-section-title-card"><i class="fa-solid fa-shield-halved"></i> Card Controls</h3>
                            <p style="font-size: 0.8rem; color: var(--text-secondary); line-height: 1.5; margin-bottom: 1.5rem;">Quickly secure your card in case of loss. Note: Cards blocked by administrators can only be reactivated via unblock request approval.</p>
                        </div>
                        <div style="display: flex; flex-direction: column; gap: 0.5rem;">
                            <asp:Button ID="btnToggleBlock" runat="server" Text="Block Card" CssClass="btn-auth-submit" style="padding: 10px;" OnClick="btnToggleBlock_Click" CausesValidation="false" />
                            <asp:Button ID="btnReplaceCard" runat="server" Text="Replace Card" CssClass="btn-auth-submit" style="padding: 10px; background: rgba(245, 158, 11, 0.1); border: 1px solid rgba(245, 158, 11, 0.2); color: var(--accent-warning); margin-top: 0;" OnClick="btnReplaceCard_Click" CausesValidation="false" />
                        </div>
                    </div>

                    <!-- 4. PIN Management -->
                    <div class="details-section-box-card">
                        <h3 class="details-section-title-card"><i class="fa-solid fa-key"></i> PIN Management</h3>
                        <div class="form-group-custom" style="margin-bottom: 0.75rem;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Current PIN</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-lock input-icon"></i>
                                <asp:TextBox ID="txtOldPin" runat="server" TextMode="Password" MaxLength="4" CssClass="form-control-custom" placeholder="xxxx"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvOldPin" runat="server" 
                                ControlToValidate="txtOldPin" 
                                ValidationGroup="PinGroup"
                                ErrorMessage="Current PIN is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                            <asp:RegularExpressionValidator ID="revOldPin" runat="server" 
                                ControlToValidate="txtOldPin" 
                                ValidationGroup="PinGroup"
                                ValidationExpression="^\d{4}$" 
                                ErrorMessage="Current PIN must be 4 digits." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RegularExpressionValidator>
                        </div>
                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-bottom: 1rem;">
                            <div class="form-group-custom" style="margin-bottom: 0;">
                                <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">New PIN</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-key input-icon"></i>
                                    <asp:TextBox ID="txtNewPin" runat="server" TextMode="Password" MaxLength="4" CssClass="form-control-custom" placeholder="xxxx"></asp:TextBox>
                                </div>
                                <asp:RequiredFieldValidator ID="rfvNewPin" runat="server" 
                                    ControlToValidate="txtNewPin" 
                                    ValidationGroup="PinGroup"
                                    ErrorMessage="New PIN is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RegularExpressionValidator ID="revNewPin" runat="server" 
                                    ControlToValidate="txtNewPin" 
                                    ValidationGroup="PinGroup"
                                    ValidationExpression="^\d{4}$" 
                                    ErrorMessage="New PIN must be 4 digits." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom: 0;">
                                <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Confirm PIN</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-key input-icon"></i>
                                    <asp:TextBox ID="txtConfirmPin" runat="server" TextMode="Password" MaxLength="4" CssClass="form-control-custom" placeholder="xxxx"></asp:TextBox>
                                </div>
                                <asp:RequiredFieldValidator ID="rfvConfirmPin" runat="server" 
                                    ControlToValidate="txtConfirmPin" 
                                    ValidationGroup="PinGroup"
                                    ErrorMessage="Confirm PIN is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:CompareValidator ID="cvConfirmPin" runat="server" 
                                    ControlToValidate="txtConfirmPin" 
                                    ControlToCompare="txtNewPin" 
                                    ValidationGroup="PinGroup"
                                    Operator="Equal" 
                                    Type="String" 
                                    ErrorMessage="PINs do not match." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:CompareValidator>
                            </div>
                        </div>
                        <asp:Button ID="btnUpdatePin" runat="server" Text="Update Card PIN" CssClass="btn-auth-submit" style="padding: 10px;" OnClick="btnUpdatePin_Click" ValidationGroup="PinGroup" formnovalidate="formnovalidate" />
                    </div>
                </div>

                <!-- New Cards Transactions Workspace (Bill Pay & Simulations) -->
                <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 2rem; margin-top: 2rem;">
                    
                    <!-- Pay Credit Card Bill Panel -->
                    <asp:Panel ID="pnlPayBillCenter" runat="server" Visible="false" CssClass="details-section-box-card">
                        <h3 class="details-section-title-card"><i class="fa-solid fa-receipt"></i> Pay Credit Card Bill</h3>
                        <p style="font-size: 0.8rem; color: var(--text-secondary); line-height: 1.5; margin-bottom: 1.25rem;">
                            Pay off your outstanding credit card balance instantly from one of your active bank accounts.
                        </p>
                        <div class="form-group-custom" style="margin-bottom: 0.75rem;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Source Deposit Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlPayBillSource" runat="server" />
                            </div>
                        </div>
                        <div class="form-group-custom" style="margin-bottom: 1.25rem;">
                            <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Payment Amount (&#8377;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                <asp:TextBox ID="txtPayBillAmount" runat="server" CssClass="form-control-custom" placeholder="0.00"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvPayBillAmount" runat="server" 
                                ControlToValidate="txtPayBillAmount" 
                                ValidationGroup="PayBillGroup"
                                ErrorMessage="Payment amount is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                            <asp:RangeValidator ID="rvPayBillAmount" runat="server" 
                                ControlToValidate="txtPayBillAmount" 
                                ValidationGroup="PayBillGroup"
                                MinimumValue="1" 
                                MaximumValue="10000000" 
                                Type="Double" 
                                ErrorMessage="Payment amount must be at least ₹1.00." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RangeValidator>
                        </div>
                        <asp:Button ID="btnPayBill" runat="server" Text="Submit Bill Payment" CssClass="btn-auth-submit" style="padding: 10px;" OnClick="btnPayBill_Click" ValidationGroup="PayBillGroup" formnovalidate="formnovalidate" />
                    </asp:Panel>
                </div>
            </div>
        </asp:Panel>

        <!-- Debit Card Center Panel (Only visible if customer doesn't have an active Debit card) -->
        <asp:Panel ID="pnlDebitCardCenter" runat="server" CssClass="request-card-panel" style="margin-bottom: 2rem;">
            <div class="metric-glow" style="top: -60px; right: -60px; width: 180px; height: 180px; background: radial-gradient(circle, rgba(59, 130, 246, 0.15) 0%, rgba(59, 130, 246, 0) 70%);"></div>
            <h2 style="font-size: 1.35rem; font-weight: 600; margin-bottom: 0.4rem; color: var(--text-primary); display: flex; align-items: center; gap: 0.75rem;">
                <i class="fa-solid fa-credit-card" style="color: var(--accent-primary);"></i>
                <span>Get Instant Virtual Debit Card</span>
            </h2>
            <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.5rem;">Instantly generate a virtual debit card connected directly to your active Checking or Savings account. No credit checks required.</p>
            <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 1.5rem; align-items: flex-end;">
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Cardholder Name</label>
                    <div class="input-group-custom">
                        <i class="fa-solid fa-user input-icon"></i>
                        <asp:TextBox ID="txtDebitHolderName" runat="server" CssClass="form-control-custom" placeholder="e.g. John Doe" style="margin-bottom:0;"></asp:TextBox>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvDebitHolderName" runat="server" 
                        ControlToValidate="txtDebitHolderName" 
                        ValidationGroup="DebitIssueGroup"
                        ErrorMessage="Cardholder name is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                </div>
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Set 4-Digit PIN</label>
                    <div class="input-group-custom">
                        <i class="fa-solid fa-key input-icon"></i>
                        <asp:TextBox ID="txtDebitPin" runat="server" TextMode="Password" MaxLength="4" CssClass="form-control-custom" placeholder="xxxx" style="margin-bottom:0;"></asp:TextBox>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvDebitPin" runat="server" 
                        ControlToValidate="txtDebitPin" 
                        ValidationGroup="DebitIssueGroup"
                        ErrorMessage="PIN is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revDebitPin" runat="server" 
                        ControlToValidate="txtDebitPin" 
                        ValidationGroup="DebitIssueGroup"
                        ValidationExpression="^\d{4}$" 
                        ErrorMessage="PIN must be 4 digits." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RegularExpressionValidator>
                </div>
                <div>
                    <asp:Button ID="btnIssueDebit" runat="server" Text="Generate Debit Card" CssClass="btn-auth-submit" style="padding: 12px 24px; margin-top: 0; width: auto;" OnClick="btnIssueDebit_Click" ValidationGroup="DebitIssueGroup" formnovalidate="formnovalidate" />
                </div>
            </div>
        </asp:Panel>

        <!-- Credit Cards & Facility Hub -->
        <asp:Panel ID="pnlCreditHub" runat="server">
            <!-- Sub-panel 1: Teaser to Apply for Credit Facility -->
            <asp:Panel ID="pnlCreditFacilityApplyTeaser" runat="server" CssClass="request-card-panel" style="margin-bottom: 2rem;">
                <div class="metric-glow" style="top: -60px; right: -60px; width: 180px; height: 180px; background: radial-gradient(circle, rgba(217, 119, 6, 0.15) 0%, rgba(217, 119, 6, 0) 70%);"></div>
                <h2 style="font-size: 1.35rem; font-weight: 600; margin-bottom: 0.4rem; color: var(--text-primary); display: flex; align-items: center; gap: 0.75rem;">
                    <i class="fa-solid fa-sack-dollar" style="color: var(--accent-warning);"></i>
                    <span>Apply for Credit Borrowing Capacity</span>
                </h2>
                <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.5rem;">Unlock virtual credit cards with a shared limit by applying for a credit facility. Get evaluated up to $500,000 credit limit based on your profile.</p>
                <asp:Button ID="btnShowFacilityForm" runat="server" Text="Apply for Credit Facility" CssClass="btn-auth-submit" style="padding: 12px 24px; background: linear-gradient(135deg, #d97706, #b45309); border: none; width: auto; margin-top: 0;" OnClick="btnShowFacilityForm_Click" CausesValidation="false" />
            </asp:Panel>

            <!-- Sub-panel 2: Credit Facility Application Form -->
            <asp:Panel ID="pnlCreditFacilityForm" runat="server" CssClass="request-card-panel" Visible="false" style="margin-bottom: 2rem;">
                <h2 style="font-size: 1.35rem; font-weight: 600; margin-bottom: 0.4rem; color: var(--text-primary); display: flex; align-items: center; gap: 0.75rem;">
                    <i class="fa-solid fa-file-invoice-dollar" style="color: var(--accent-warning);"></i>
                    <span>Credit Facility Application Form</span>
                </h2>
                <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.5rem;">Please provide your financial details for credit risk underwriting assessment.</p>
                
                <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 1.5rem; margin-bottom: 1.5rem;">
                    <div class="form-group-custom" style="margin-bottom:0;">
                        <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Requested Credit Limit ($)</label>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-dollar-sign input-icon"></i>
                            <asp:TextBox ID="txtFacilityLimit" runat="server" CssClass="form-control-custom" placeholder="e.g. 50000" style="margin-bottom:0;"></asp:TextBox>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvFacilityLimit" runat="server" 
                            ControlToValidate="txtFacilityLimit" 
                            ValidationGroup="FacilityGroup"
                            ErrorMessage="Requested limit is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                        <asp:RangeValidator ID="rvFacilityLimit" runat="server" 
                            ControlToValidate="txtFacilityLimit" 
                            ValidationGroup="FacilityGroup"
                            MinimumValue="100" 
                            MaximumValue="500000" 
                            Type="Double" 
                            ErrorMessage="Limit must be between 100 and 500,000." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RangeValidator>
                    </div>
                    <div class="form-group-custom" style="margin-bottom:0;">
                        <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Employment Status</label>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-briefcase input-icon"></i>
                            <asp:DropDownList ID="ddlFacilityEmployment" runat="server" CssClass="form-control-custom" style="margin-bottom:0; height: 45px; background: rgba(0,0,0,0.2); color: var(--text-primary); border: 1px solid var(--glass-border); border-radius: 8px; padding-left: 40px; width: 100%;">
                                <asp:ListItem Text="Salaried" Value="Salaried"></asp:ListItem>
                                <asp:ListItem Text="Self-Employed" Value="Self-Employed"></asp:ListItem>
                                <asp:ListItem Text="Business Owner" Value="Business Owner"></asp:ListItem>
                                <asp:ListItem Text="Unemployed / Student" Value="Unemployed"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>
                    <div class="form-group-custom" style="margin-bottom:0;">
                        <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Monthly Income ($)</label>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-wallet input-icon"></i>
                            <asp:TextBox ID="txtFacilityIncome" runat="server" CssClass="form-control-custom" placeholder="e.g. 8000" style="margin-bottom:0;"></asp:TextBox>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvFacilityIncome" runat="server" 
                            ControlToValidate="txtFacilityIncome" 
                            ValidationGroup="FacilityGroup"
                            ErrorMessage="Monthly income is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                        <asp:RangeValidator ID="rvFacilityIncome" runat="server" 
                            ControlToValidate="txtFacilityIncome" 
                            ValidationGroup="FacilityGroup"
                            MinimumValue="1" 
                            MaximumValue="100000000" 
                            Type="Double" 
                            ErrorMessage="Please enter a valid positive income." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RangeValidator>
                    </div>
                    <div class="form-group-custom" style="margin-bottom:0;">
                        <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Primary Income Source</label>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-hand-holding-dollar input-icon"></i>
                            <asp:TextBox ID="txtFacilitySource" runat="server" CssClass="form-control-custom" placeholder="e.g. Salary, Business" style="margin-bottom:0;"></asp:TextBox>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvFacilitySource" runat="server" 
                            ControlToValidate="txtFacilitySource" 
                            ValidationGroup="FacilityGroup"
                            ErrorMessage="Income source is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                    </div>
                    <div class="form-group-custom" style="grid-column: span 2; margin-bottom:0;">
                        <label style="font-size: 0.8rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Purpose of Credit Borrowing</label>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-circle-question input-icon"></i>
                            <asp:TextBox ID="txtFacilityPurpose" runat="server" CssClass="form-control-custom" placeholder="e.g. Personal expenses, Business investment" style="margin-bottom:0;"></asp:TextBox>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvFacilityPurpose" runat="server" 
                            ControlToValidate="txtFacilityPurpose" 
                            ValidationGroup="FacilityGroup"
                            ErrorMessage="Borrowing purpose is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                    </div>
                </div>
                
                <div style="display: flex; gap: 1rem;">
                    <asp:Button ID="btnSubmitFacility" runat="server" Text="Submit Application" CssClass="btn-auth-submit" style="padding: 12px 24px; background: linear-gradient(135deg, #10b981, #059669); border: none; width: auto; margin-top: 0;" OnClick="btnSubmitFacility_Click" ValidationGroup="FacilityGroup" formnovalidate="formnovalidate" />
                    <asp:Button ID="btnCancelFacility" runat="server" Text="Cancel" CssClass="btn-auth-submit" style="padding: 12px 24px; background: rgba(255, 255, 255, 0.05); border: 1px solid var(--glass-border); color: var(--text-secondary); width: auto; margin-top: 0;" OnClick="btnCancelFacility_Click" CausesValidation="false" />
                </div>
            </asp:Panel>

            <!-- Sub-panel 3: Credit Facility Pending Review -->
            <asp:Panel ID="pnlCreditFacilityReview" runat="server" CssClass="request-card-panel" Visible="false" style="margin-bottom: 2rem;">
                <div style="text-align: center; padding: 1.5rem;">
                    <i class="fa-solid fa-hourglass-half" style="font-size: 3rem; color: var(--accent-warning); margin-bottom: 1rem;"></i>
                    <h3 style="color: var(--text-primary); font-size: 1.25rem; margin-bottom: 0.5rem;">Credit Facility Application Pending Review</h3>
                    <p style="color: var(--text-secondary); font-size: 0.9rem; max-width: 600px; margin: 0 auto 1.5rem;">
                        Our credit assessment committee is evaluating your borrowing limit request of 
                        <strong><asp:Literal ID="litReviewLimit" runat="server"></asp:Literal></strong>. 
                        We will notify you as soon as a decision is made.
                    </p>
                    <div style="display: inline-block; background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 0.75rem 1.5rem; border-radius: 8px; font-size: 0.85rem; color: var(--text-secondary);">
                        Applied Status: <span style="color: var(--accent-warning); font-weight: 600;">UNDER REVIEW</span>
                    </div>
                </div>
            </asp:Panel>

            <!-- Sub-panel 4: Credit Facility Active Dashboard & Credit Card Request -->
            <asp:Panel ID="pnlCreditFacilityActive" runat="server" CssClass="request-card-panel" Visible="false" style="margin-bottom: 2rem;">
                <div style="display: grid; grid-template-columns: 1.2fr 1fr; gap: 2rem;">
                    <div>
                        <h2 style="font-size: 1.35rem; font-weight: 600; margin-bottom: 0.4rem; color: var(--text-primary); display: flex; align-items: center; gap: 0.75rem;">
                            <i class="fa-solid fa-shield-heart" style="color: var(--accent-success);"></i>
                            <span>Active Credit Facility</span>
                        </h2>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.5rem;">You have an active credit line. All virtual credit cards share this capacity.</p>
                        
                        <div style="display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 1rem; margin-bottom: 1.5rem;">
                            <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Total Limit</div>
                                <div style="font-size: 1.2rem; font-weight: 700; color: var(--text-primary);"><asp:Literal ID="litHubTotalLimit" runat="server">$0.00</asp:Literal></div>
                            </div>
                            <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Available</div>
                                <div style="font-size: 1.2rem; font-weight: 700; color: var(--accent-success);"><asp:Literal ID="litHubAvailableLimit" runat="server">$0.00</asp:Literal></div>
                            </div>
                            <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Outstanding</div>
                                <div style="font-size: 1.2rem; font-weight: 700; color: var(--accent-danger);"><asp:Literal ID="litHubOutstanding" runat="server">$0.00</asp:Literal></div>
                            </div>
                        </div>
                    </div>
                    
                    <div style="border-left: 1px solid var(--glass-border); padding-left: 2rem; display: flex; flex-direction: column; justify-content: center;">
                        <asp:Panel ID="pnlCCRequestControls" runat="server">
                            <h3 style="font-size: 1.05rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem;">Request Virtual Credit Card</h3>
                            <p style="color: var(--text-secondary); font-size: 0.8rem; margin-bottom: 1.25rem;">Get a digital credit card contract linked to your facility. Max 5 cards allowed.</p>
                            <asp:Button ID="btnRequestCreditCard" runat="server" Text="Request Credit Card Securely" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; margin-top: 0; background: linear-gradient(135deg, #2563eb, #1d4ed8); border: none;" OnClick="btnRequestCreditCard_Click" />
                        </asp:Panel>
                        
                        <asp:Panel ID="pnlCCRequestPending" runat="server" Visible="false" style="text-align: center;">
                            <i class="fa-solid fa-hourglass-half" style="font-size: 2rem; color: var(--accent-warning); margin-bottom: 0.5rem; display: inline-block;"></i>
                            <span style="font-size: 0.9rem; font-weight: 600; color: var(--text-primary); display: block; margin-bottom: 0.25rem;">Credit Card Application Pending</span>
                            <span style="font-size: 0.78rem; color: var(--text-secondary); display: block;">An administrator is reviewing your card request.</span>
                        </asp:Panel>
                         <asp:Panel ID="pnlCCLimitReached" runat="server" Visible="false" style="text-align: center; color: var(--accent-danger); font-weight: 600;">
                             <i class="fa-solid fa-triangle-exclamation" style="font-size: 2rem; margin-bottom: 0.5rem; display: inline-block;"></i>
                             <span style="display: block;">Max Credit Cards (5) Reached</span>
                         </asp:Panel>
                    </div>
                </div>
            </asp:Panel>
        </asp:Panel>

        <!-- Guidelines Legend Desk -->
        <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
            <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-question" style="color: var(--accent-primary);"></i> Quick Card Guidelines Desk</h4>
            <ul style="padding-left: 1.25rem; line-height: 1.6;">
                <li><strong>Virtual Cards</strong> are designed for secure online payments and feature a daily withdrawal cap of $2,000.</li>
                <li><strong>Debit Cards</strong> support standard offline and ATM processing with a daily withdrawal cap of $5,000.</li>
                <li>A default 4-digit PIN is generated upon registration. Please change it immediately using the secure <strong>PIN Management</strong> workspace.</li>
            </ul>
        </div>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        // Helper to bind selector clicks to LinkButton command triggers
        function selectCard(cardId) {
            var btn = document.getElementById("btnSelect_" + cardId);
            if (btn) btn.click();
        }
    </script>
</asp:Content>
