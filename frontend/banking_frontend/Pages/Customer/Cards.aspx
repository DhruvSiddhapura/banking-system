<%@ Page Title="Card Management" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Cards.aspx.cs" Inherits="banking_frontend.Customer.Cards" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Cards.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <!-- 1. Page Header -->
    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem; flex-wrap: wrap; gap: 1rem;">
        <div>
            <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Card Management</h1>
            <p style="color: var(--text-secondary); font-size: 0.95rem;">Configure and secure your debit and virtual cards.</p>
        </div>
        <asp:UpdatePanel ID="updHeaderActions" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
                <div style="display: flex; gap: 0.75rem; align-items: center; flex-wrap: wrap;">
                    <asp:PlaceHolder ID="phHeaderGetDebitCard" runat="server">
                        <asp:LinkButton ID="btnOpenDebitModal" runat="server" CssClass="btn-auth-submit" style="padding: 8px 18px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer; text-decoration: none; display: inline-flex; align-items: center;" OnClick="btnOpenDebitModal_Click" CausesValidation="false">
                            <i class="fa-solid fa-plus" style="margin-right: 6px;"></i>Get Debit Card
                        </asp:LinkButton>
                    </asp:PlaceHolder>
                    <asp:PlaceHolder ID="phHeaderApplyCreditFacility" runat="server">
                        <asp:LinkButton ID="btnOpenFacilityModal" runat="server" CssClass="btn-auth-submit" style="padding: 8px 18px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, #d97706, #b45309); border: none; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center;" OnClick="btnOpenFacilityModal_Click" CausesValidation="false">
                            <i class="fa-solid fa-plus" style="margin-right: 6px;"></i>Apply for Credit Facility
                        </asp:LinkButton>
                    </asp:PlaceHolder>
                    <span class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-credit-card" style="color: var(--accent-primary); margin-right: 6px;"></i>Card Security Active</span>
                </div>
            </ContentTemplate>
        </asp:UpdatePanel>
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
        <asp:UpdatePanel ID="updCardsWorkspace" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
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
                                <asp:LinkButton ID="btnSelectCard" runat="server" CommandName="SelectCard" CommandArgument='<%# Eval("CardId") %>'
                                    CssClass='<%# "plastic-card-selector " + (Eval("CardType").ToString() == "Credit Card" ? "credit-card-style " : "debit-card-style ") + (Eval("IsSelected").ToString() == "True" ? "selected-card " : "") + (Eval("Status").ToString() == "Blocked" ? "blocked-card " : "") + (Eval("Status").ToString() == "Replaced" ? "replaced-card " : "") %>'
                                    style="text-decoration: none; text-align: left; display: block; cursor: pointer;">
                                    <div>
                                        <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1.25rem;">
                                            <div style="display: flex; align-items: center; gap: 8px;">
                                                <span style="font-size: 0.75rem; font-weight: 600; color: rgba(255, 255, 255, 0.85); letter-spacing: 0.5px; text-transform: uppercase;">
                                                    <%# Eval("CardType") %>
                                                </span>
                                                <%# Eval("Status").ToString() == "Replaced" ? "<span style='font-size: 0.65rem; background: rgba(239,68,68,0.25); color: #fca5a5; padding: 2px 6px; border-radius: 4px; font-weight: 600; text-transform: uppercase; border: 1px solid rgba(239,68,68,0.4);'>REPLACED</span>" : (Eval("Status").ToString() == "Blocked" ? "<span style='font-size: 0.65rem; background: rgba(245,158,11,0.25); color: #fde68a; padding: 2px 6px; border-radius: 4px; font-weight: 600; text-transform: uppercase; border: 1px solid rgba(245,158,11,0.4);'>BLOCKED</span>" : ((bool)Eval("IsReplacementPending") ? "<span style='font-size: 0.65rem; background: rgba(59,130,246,0.25); color: #93c5fd; padding: 2px 6px; border-radius: 4px; font-weight: 600; text-transform: uppercase; border: 1px solid rgba(59,130,246,0.4);'>REPLACE PENDING</span>" : "")) %>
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
                                </asp:LinkButton>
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
                                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem;">
                                    <h3 class="details-section-title-card" style="margin-bottom: 0;"><i class="fa-solid fa-circle-info"></i> Card Profile</h3>
                                    <asp:LinkButton ID="lnkToggleReveal" runat="server" OnClick="lnkToggleReveal_Click" CausesValidation="false" style="background: rgba(255,255,255,0.05); border: 1px solid var(--glass-border); color: var(--text-secondary); font-size: 0.75rem; padding: 4px 10px; border-radius: 6px; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center; gap: 6px;">
                                        <i class="fa-solid fa-eye"></i> <asp:Literal ID="litRevealText" runat="server">Reveal Details</asp:Literal>
                                    </asp:LinkButton>
                                </div>
                                <div class="details-data-row-card">
                                    <span class="details-data-label-card">Card Number</span>
                                    <span class="details-data-value-card">
                                        <asp:Literal ID="litSelCardNum" runat="server">N/A</asp:Literal>
                                    </span>
                                </div>
                                <div class="details-data-row-card">
                                    <span class="details-data-label-card">CVV</span>
                                    <span class="details-data-value-card">
                                        <asp:Literal ID="litSelCVV" runat="server">N/A</asp:Literal>
                                    </span>
                                </div>
                                <div class="details-data-row-card">
                                    <span class="details-data-label-card">Card PIN</span>
                                    <span class="details-data-value-card">
                                        <asp:Literal ID="litSelPin" runat="server">N/A</asp:Literal>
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
                                        <span class="details-data-value-card" style="color: var(--accent-success);"><asp:Literal ID="litSelLimit" runat="server">&#8377;0.00</asp:Literal></span>
                                    </div>
                                </asp:PlaceHolder>

                                <asp:Panel ID="pnlCreditCardDetails" runat="server" Visible="false">
                                    <div class="details-data-row-card">
                                        <span class="details-data-label-card">Credit Limit</span>
                                        <span class="details-data-value-card"><asp:Literal ID="litSelCreditLimit" runat="server">&#8377;0.00</asp:Literal></span>
                                    </div>
                                    <div class="details-data-row-card">
                                        <span class="details-data-label-card">Outstanding Balance</span>
                                        <span class="details-data-value-card" style="color: var(--accent-danger);"><asp:Literal ID="litSelOutstanding" runat="server">&#8377;0.00</asp:Literal></span>
                                    </div>
                                    <div class="details-data-row-card">
                                        <span class="details-data-label-card">Available Credit</span>
                                        <span class="details-data-value-card" style="color: var(--accent-success);"><asp:Literal ID="litSelAvailableCredit" runat="server">&#8377;0.00</asp:Literal></span>
                                    </div>
                                </asp:Panel>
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
                                
                                <asp:Panel ID="pnlPinSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1rem; padding: 10px 14px; font-size: 0.85rem;">
                                    <i class="fa-solid fa-circle-check"></i>
                                    <span><asp:Literal ID="litPinSuccessMsg" runat="server"></asp:Literal></span>
                                </asp:Panel>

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
                                    <asp:Label ID="lblOldPinError" runat="server" CssClass="error-message" Visible="false" style="display: block;"></asp:Label>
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
                                <asp:Button ID="btnUpdatePin" runat="server" Text="Update Card PIN" CssClass="btn-auth-submit" style="padding: 10px; width: 100%; margin-top: 0.5rem;" OnClick="btnUpdatePin_Click" ValidationGroup="PinGroup" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <!-- Credit Cards & Facility Hub -->
                <asp:Panel ID="pnlCreditHub" runat="server">
                    <!-- Sub-panel: Credit Facility Pending Review -->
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

                    <!-- Sub-panel: Credit Facility Active Dashboard & Credit Card Request -->
                    <asp:Panel ID="pnlCreditFacilityActive" runat="server" CssClass="request-card-panel" Visible="false" style="margin-bottom: 2rem;">
                        <div style="display: grid; grid-template-columns: 1.2fr 1fr; gap: 2rem;">
                            <div>
                                <h2 style="font-size: 1.35rem; font-weight: 600; margin-bottom: 0.4rem; color: var(--text-primary); display: flex; align-items: center; gap: 0.75rem;">
                                    <i class="fa-solid fa-shield-heart" style="color: var(--accent-success);"></i>
                                    <span>Active Credit Facility</span>
                                </h2>
                                <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.5rem;">You have an active credit line. All virtual credit cards share this capacity.</p>
                                
                                <div style="display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                                    <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                        <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Total Limit</div>
                                        <div style="font-size: 1.2rem; font-weight: 700; color: var(--text-primary);"><asp:Literal ID="litHubTotalLimit" runat="server">&#8377;0.00</asp:Literal></div>
                                    </div>
                                    <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                        <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Available</div>
                                        <div style="font-size: 1.2rem; font-weight: 700; color: var(--accent-success);"><asp:Literal ID="litHubAvailableLimit" runat="server">&#8377;0.00</asp:Literal></div>
                                    </div>
                                    <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1rem; border-radius: 12px; text-align: center;">
                                        <div style="font-size: 0.72rem; color: var(--text-muted); text-transform: uppercase; margin-bottom: 0.25rem; font-weight: 600;">Outstanding</div>
                                        <div style="font-size: 1.2rem; font-weight: 700; color: var(--accent-danger);"><asp:Literal ID="litHubOutstanding" runat="server">&#8377;0.00</asp:Literal></div>
                                    </div>
                                </div>

                                <div style="margin-top: 1rem;">
                                    <asp:LinkButton ID="btnOpenPayBillModal" runat="server" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; margin-top: 0; background: linear-gradient(135deg, #2563eb, #1d4ed8); border: none; cursor: pointer; text-decoration: none; display: inline-block;" OnClick="btnOpenPayBillModal_Click" CausesValidation="false">
                                        Pay Credit Bill
                                    </asp:LinkButton>
                                </div>
                            </div>
                            
                            <div style="border-left: 1px solid var(--glass-border); padding-left: 2rem; display: flex; flex-direction: column; justify-content: center;">
                                <asp:Panel ID="pnlCCRequestControls" runat="server">
                                    <h3 style="font-size: 1.05rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem;">Request Virtual Credit Card</h3>
                                    <p style="color: var(--text-secondary); font-size: 0.8rem; margin-bottom: 1.25rem;">Get a digital credit card contract linked to your facility. Max 5 cards allowed.</p>
                                    <asp:Button ID="btnRequestCreditCard" runat="server" Text="Request Credit Card Securely" CssClass="btn-auth-submit" style="padding: 10px 20px; width: auto; margin-top: 0; background: linear-gradient(135deg, #2563eb, #1d4ed8); border: none; cursor: pointer;" OnClick="btnRequestCreditCard_Click" />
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

                <!-- 1. Get Instant Virtual Debit Card Modal Dialogue Box -->
                <asp:Panel ID="pnlDebitCardModal" runat="server" Visible="false" style="display: flex; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
                    <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 520px; box-shadow: var(--shadow-lg); position: relative; overflow: visible;">
                        <!-- Close Button -->
                        <asp:LinkButton ID="btnCloseDebitX" runat="server" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" OnClick="btnCancelDebitModal_Click" CausesValidation="false">
                            <i class="fa-solid fa-xmark"></i>
                        </asp:LinkButton>

                        <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                            <i class="fa-solid fa-credit-card" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                            <span>Get Instant Virtual Debit Card</span>
                        </h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Instantly generate a virtual debit card connected directly to your active Checking or Savings account. No credit checks required.</p>
                        
                        <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                        <asp:Panel ID="pnlDebitModalError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.25rem;">
                            <i class="fa-solid fa-circle-exclamation"></i>
                            <span><asp:Literal ID="litDebitModalError" runat="server"></asp:Literal></span>
                        </asp:Panel>

                        <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                            <div class="form-group-custom" style="margin-bottom: 0;">
                                <label style="font-size: 0.85rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Linked Deposit Account</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-wallet input-icon"></i>
                                    <uc:DropDown ID="ddlDebitAccount" runat="server" />
                                </div>
                            </div>
                            <div class="form-group-custom" style="margin-bottom: 0;">
                                <label style="font-size: 0.85rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Cardholder Name</label>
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
                                <label style="font-size: 0.85rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Set 4-Digit PIN</label>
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
                                    ErrorMessage="PIN must be exactly 4 digits." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom: 0;">
                                <label style="font-size: 0.85rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Confirm 4-Digit PIN</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-lock input-icon"></i>
                                    <asp:TextBox ID="txtConfirmDebitPin" runat="server" TextMode="Password" MaxLength="4" CssClass="form-control-custom" placeholder="xxxx" style="margin-bottom:0;"></asp:TextBox>
                                </div>
                                <asp:RequiredFieldValidator ID="rfvConfirmDebitPin" runat="server" 
                                    ControlToValidate="txtConfirmDebitPin" 
                                    ValidationGroup="DebitIssueGroup"
                                    ErrorMessage="Confirm PIN is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RegularExpressionValidator ID="revConfirmDebitPin" runat="server" 
                                    ControlToValidate="txtConfirmDebitPin" 
                                    ValidationGroup="DebitIssueGroup"
                                    ValidationExpression="^\d{4}$" 
                                    ErrorMessage="Confirm PIN must be exactly 4 digits." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                                <asp:CompareValidator ID="cvConfirmDebitPin" runat="server" 
                                    ControlToValidate="txtConfirmDebitPin" 
                                    ControlToCompare="txtDebitPin" 
                                    ValidationGroup="DebitIssueGroup"
                                    Operator="Equal" 
                                    Type="String" 
                                    ErrorMessage="PINs do not match." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:CompareValidator>
                            </div>
                        </div>

                        <div style="display: flex; gap: 1rem; align-items: center;">
                            <asp:Button ID="btnIssueDebit" runat="server" Text="Generate Debit Card" CssClass="btn-auth-submit" style="padding: 12px 24px; margin-top: 0; width: 100%; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClick="btnIssueDebit_Click" ValidationGroup="DebitIssueGroup" />
                            <asp:Button ID="btnCancelDebitModal" runat="server" Text="Cancel" CssClass="btn-auth-submit" style="padding: 12px 24px; background: rgba(255, 255, 255, 0.05); border: 1px solid var(--glass-border); color: var(--text-secondary); width: auto; margin-top: 0; cursor: pointer;" OnClick="btnCancelDebitModal_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>

                <!-- 2. Apply for Credit Facility Modal Dialogue Box -->
                <asp:Panel ID="pnlCreditFacilityModal" runat="server" Visible="false" style="display: flex; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
                    <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 580px; box-shadow: var(--shadow-lg); position: relative; overflow-y: auto; max-height: 90vh;">
                        <!-- Close Button -->
                        <asp:LinkButton ID="btnCloseFacilityX" runat="server" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" OnClick="btnCancelFacilityModal_Click" CausesValidation="false">
                            <i class="fa-solid fa-xmark"></i>
                        </asp:LinkButton>

                        <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                            <i class="fa-solid fa-sack-dollar" style="color: var(--accent-warning); font-size: 1.35rem;"></i>
                            <span>Apply for Credit Borrowing Capacity</span>
                        </h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Unlock virtual credit cards with a shared limit by applying for a credit facility. Get evaluated up to &#8377;500,000 credit limit based on your profile.</p>
                        
                        <div style="border-bottom: 4px solid rgba(217, 119, 6, 0.35); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                        <asp:Panel ID="pnlFacilityModalError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.25rem;">
                            <i class="fa-solid fa-circle-exclamation"></i>
                            <span><asp:Literal ID="litFacilityModalError" runat="server"></asp:Literal></span>
                        </asp:Panel>

                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem; margin-bottom: 1.5rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Requested Limit (&#8377;)</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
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
                                <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Employment Status</label>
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
                                <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Monthly Income (&#8377;)</label>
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
                                    ErrorMessage="Enter a valid positive income." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RangeValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Income Source</label>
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
                                <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Purpose of Credit Borrowing</label>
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
                        
                        <div style="display: flex; gap: 1rem; align-items: center;">
                            <asp:Button ID="btnSubmitFacility" runat="server" Text="Submit Application" CssClass="btn-auth-submit" style="padding: 12px 24px; background: linear-gradient(135deg, #d97706, #b45309); border: none; width: 100%; margin-top: 0; cursor: pointer;" OnClick="btnSubmitFacility_Click" ValidationGroup="FacilityGroup" />
                            <asp:Button ID="btnCancelFacilityModal" runat="server" Text="Cancel" CssClass="btn-auth-submit" style="padding: 12px 24px; background: rgba(255, 255, 255, 0.05); border: 1px solid var(--glass-border); color: var(--text-secondary); width: auto; margin-top: 0; cursor: pointer;" OnClick="btnCancelFacilityModal_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>

                <!-- 3. Pay Credit Card Bill Modal Dialogue Box -->
                <asp:Panel ID="pnlPayBillModal" runat="server" Visible="false" style="display: flex; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
                    <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2.25rem 2rem 2.5rem; width: 100%; max-width: 520px; box-shadow: var(--shadow-lg); position: relative; overflow-y: auto; max-height: 90vh;">
                        <!-- Close Button -->
                        <asp:LinkButton ID="btnClosePayBillX" runat="server" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" OnClick="btnCancelPayBillModal_Click" CausesValidation="false">
                            <i class="fa-solid fa-xmark"></i>
                        </asp:LinkButton>

                        <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                            <i class="fa-solid fa-receipt" style="color: var(--accent-primary); font-size: 1.35rem;"></i>
                            <span>Pay Credit Card Bill</span>
                        </h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Pay off your outstanding credit facility balance instantly from one of your active bank accounts.</p>
                        
                        <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.35); padding-bottom: 0.6rem; margin-bottom: 1.25rem;"></div>

                        <asp:Panel ID="pnlPayBillModalError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.25rem;">
                            <i class="fa-solid fa-circle-exclamation"></i>
                            <span><asp:Literal ID="litPayBillModalError" runat="server"></asp:Literal></span>
                        </asp:Panel>

                        <!-- Current Total Outstanding Highlight Card -->
                        <div style="display: flex; justify-content: space-between; align-items: center; background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 0.75rem 1.25rem; border-radius: 10px; margin-bottom: 1.25rem;">
                            <span style="font-size: 0.85rem; color: var(--text-secondary); font-weight: 500;">Current Outstanding Balance:</span>
                            <span style="font-size: 1.15rem; font-weight: 700; color: var(--accent-danger);"><asp:Literal ID="litModalOutstanding" runat="server">&#8377;0.00</asp:Literal></span>
                        </div>

                        <div class="form-group-custom" style="margin-bottom: 1.25rem;">
                            <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Source Deposit Account</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-wallet input-icon"></i>
                                <uc:DropDown ID="ddlPayBillSource" runat="server" />
                            </div>
                        </div>

                        <div class="form-group-custom" style="margin-bottom: 1.5rem;">
                            <label style="font-size: 0.82rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem; font-weight: 500;">Payment Amount (&#8377;)</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                <asp:TextBox ID="txtPayBillAmount" runat="server" CssClass="form-control-custom" placeholder="0.00" style="margin-bottom:0;"></asp:TextBox>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvPayBillAmount" runat="server" 
                                ControlToValidate="txtPayBillAmount" 
                                ValidationGroup="PayBillGroup"
                                ErrorMessage="Payment amount is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                        </div>

                        <div style="display: flex; gap: 1rem; align-items: center;">
                            <asp:Button ID="btnPayBill" runat="server" Text="Submit Bill Payment" CssClass="btn-auth-submit" ValidationGroup="PayBillGroup" style="padding: 12px 24px; margin-top: 0; width: 100%; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); cursor: pointer;" OnClick="btnPayBill_Click" />
                            <asp:Button ID="btnCancelPayBillModal" runat="server" Text="Cancel" CssClass="btn-auth-submit" style="padding: 12px 24px; background: rgba(255, 255, 255, 0.05); border: 1px solid var(--glass-border); color: var(--text-secondary); width: auto; margin-top: 0; cursor: pointer;" OnClick="btnCancelPayBillModal_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>
            </ContentTemplate>
        </asp:UpdatePanel>

        <!-- Guidelines Legend Desk -->
        <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
            <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-question" style="color: var(--accent-primary);"></i> Quick Card Guidelines Desk</h4>
            <ul style="padding-left: 1.25rem; line-height: 1.6;">
                <li><strong>Virtual Cards</strong> are designed for secure online payments and feature a daily withdrawal cap of &#8377;2,000.</li>
                <li><strong>Debit Cards</strong> support standard offline and ATM processing with a daily withdrawal cap of &#8377;5,000.</li>
                <li>A default 4-digit PIN is generated upon registration. Please change it immediately using the secure <strong>PIN Management</strong> workspace.</li>
            </ul>
        </div>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <!-- All Cards operations, validations, modal transitions, and PIN updates are handled server-side in C# (Cards.aspx.cs). -->
</asp:Content>
