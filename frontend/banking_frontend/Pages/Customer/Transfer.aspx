<%@ Page Title="Transfer Funds" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Transfer.aspx.cs" Inherits="banking_frontend.Customer.Transfer" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Transfer.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <!-- 1. Page Header -->
    <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
        <div>
            <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Fund Transfer</h1>
            <p style="color: var(--text-secondary); font-size: 0.95rem;">Securely transfer money to your registered beneficiaries.</p>
        </div>
        <div>
            <span class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-circle-nodes" style="color: var(--accent-primary); margin-right: 6px;"></i>Internal Transfer</span>
        </div>
    </div>

    <!-- Warnings for FD / Locked / Inactive Accounts -->
    <asp:Panel ID="pnlLockedWarning" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
        <i class="fa-solid fa-circle-exclamation" style="font-size: 1.25rem;"></i>
        <div>
            <h4 style="font-weight: 600; margin-bottom: 2px;">Transactions Blocked</h4>
            <span><asp:Literal ID="litLockedWarningText" runat="server">Transactions are prohibited on Fixed Deposit profiles. Please select a Savings or Checking account using the top account selector to transfer funds.</asp:Literal></span>
        </div>
    </asp:Panel>

    <!-- Standard Transfer Form workspace -->
    <asp:Panel ID="pnlTransferForm" runat="server">
        <asp:UpdatePanel ID="updTransferWorkspace" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
                <!-- 2. Transfer Context (From Account Card) -->
                <div class="source-summary" style="margin-bottom: 1.5rem;">
                    <div class="source-metric">
                        <span class="source-metric-label">Transferring From</span>
                        <span class="source-metric-value" style="color: var(--accent-primary);">
                            <span id="lblSourceAccVal"><asp:Literal ID="litSourceAcc" runat="server">N/A</asp:Literal></span>
                        </span>
                    </div>
                    <div class="source-metric">
                        <span class="source-metric-label">Type</span>
                        <span class="source-metric-value" style="color: var(--text-primary);">
                            <asp:Literal ID="litSourceAccType" runat="server">Checking</asp:Literal>
                        </span>
                    </div>
                    <div class="source-metric">
                        <span class="source-metric-label">Status</span>
                        <span class="source-metric-value" style="color: var(--accent-success);">
                            <asp:Literal ID="litSourceAccStatus" runat="server">Active</asp:Literal>
                        </span>
                    </div>
                    <div class="source-metric">
                        <span class="source-metric-label">Available Balance</span>
                        <span class="source-metric-value" style="color: var(--accent-success);">
                            <asp:Literal ID="litSourceBalance" runat="server">&#x20B9;0.00</asp:Literal>
                        </span>
                    </div>
                </div>

                <div class="transfer-container">
                    <div class="transfer-panel">
                        <div class="metric-glow" style="top: -60px; right: -60px; width: 180px; height: 180px;"></div>

                        <asp:HiddenField ID="hfActiveTab" runat="server" Value="net-banking" />

                        <!-- Switch Tabs -->
                        <div class="payment-tabs">
                            <asp:LinkButton ID="btnTabNetBanking" runat="server" CssClass="tab-btn active" OnClick="btnTabNetBanking_Click" CausesValidation="false">
                                <i class="fa-solid fa-building-columns"></i> Net Banking
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnTabCardPayment" runat="server" CssClass="tab-btn" OnClick="btnTabCardPayment_Click" CausesValidation="false">
                                <i class="fa-regular fa-credit-card"></i> Card Payment
                            </asp:LinkButton>
                        </div>

                        <!-- Feedback Banners -->
                        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
                            <i class="fa-solid fa-circle-check"></i>
                            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
                        </asp:Panel>
                        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
                            <i class="fa-solid fa-circle-exclamation"></i>
                            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
                        </asp:Panel>

                        <!-- NET BANKING SECTION -->
                        <asp:Panel ID="pnlSecNetBanking" runat="server">
                            <!-- Toggle between select payee and enter account manually -->
                            <div style="display: flex; gap: 1.5rem; margin-bottom: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 12px 16px; border-radius: 10px; width: fit-content;">
                                <label style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <asp:RadioButton ID="rbNetRegistered" runat="server" GroupName="NetPayeeGroup" AutoPostBack="true" OnCheckedChanged="rbNetPayee_CheckedChanged" Checked="true" />
                                    <span>Select Registered Payee</span>
                                </label>
                                <label style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <asp:RadioButton ID="rbNetManual" runat="server" GroupName="NetPayeeGroup" AutoPostBack="true" OnCheckedChanged="rbNetPayee_CheckedChanged" />
                                    <span>Enter Account Manually</span>
                                </label>
                            </div>
                            <asp:HiddenField ID="hfNetPayeeType" runat="server" Value="registered" />

                            <!-- Registered Payee block -->
                            <asp:Panel ID="pnlNetRegisteredPayee" runat="server">
                                <div class="form-row">
                                    <label class="form-label-custom">Select Registered Beneficiary</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <uc:DropDown ID="ddlBeneficiary" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlBeneficiary_SelectedIndexChanged" />
                                    </div>
                                    <asp:Label ID="errNetBeneficiary" runat="server" CssClass="error-message" Visible="false">Please select a registered beneficiary.</asp:Label>
                                    <div style="margin-top: 0.5rem; display: flex; justify-content: space-between; align-items: center;">
                                        <span class="p2p-limit-tag" style="margin-top: 0;">Don't see your recipient?</span>
                                        <a href="Beneficiaries.aspx" style="font-size: 0.8rem; color: var(--accent-primary); font-weight: 600; text-decoration: underline;">Manage Beneficiaries</a>
                                    </div>
                                </div>
                            </asp:Panel>

                            <!-- Manual Payee block -->
                            <asp:Panel ID="pnlNetManualPayee" runat="server" Visible="false" style="border: 1px solid var(--glass-border); padding: 1.5rem; border-radius: 12px; background: rgba(255,255,255,0.01); margin-bottom: 1.5rem;">
                                <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-wallet input-icon"></i>
                                            <asp:TextBox ID="txtNetDestAccount" runat="server" CssClass="form-control-custom" placeholder="Enter Account Number" AutoPostBack="true" OnTextChanged="txtNetDestAccount_TextChanged"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="errNetDestAccount" runat="server" CssClass="error-message" Visible="false">Please enter recipient account number.</asp:Label>
                                    </div>
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Confirm Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-circle-check input-icon"></i>
                                            <asp:TextBox ID="txtNetDestAccountConfirm" runat="server" CssClass="form-control-custom" placeholder="Re-enter Account Number" AutoPostBack="true" OnTextChanged="txtNetDestAccount_TextChanged"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="errNetDestAccountConfirm" runat="server" CssClass="error-message" Visible="false">Recipient Account Number and confirmation do not match.</asp:Label>
                                    </div>
                                </div>
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient Name</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <asp:TextBox ID="txtNetDestName" runat="server" CssClass="form-control-custom" placeholder="Enter Full Name" ReadOnly="true" style="opacity: 0.85; background: rgba(255, 255, 255, 0.02);"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errNetDestName" runat="server" CssClass="error-message" Visible="false">Recipient account verification has failed or is in progress. Please check account details.</asp:Label>
                                </div>
                            </asp:Panel>

                            <!-- 4. Recipient Information Card (Dynamic Server populated) -->
                            <asp:Panel ID="pnlNetRecipientCard" runat="server" Visible="false" CssClass="source-summary" style="background: rgba(16, 185, 129, 0.02); border-left-color: var(--accent-success); margin-bottom: 1.5rem;">
                                <div>
                                    <span style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Recipient Details</span>
                                    <strong style="color: var(--text-primary); font-size: 0.95rem;"><asp:Literal ID="litRecName" runat="server">-</asp:Literal></strong>
                                    <span style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-top: 2px;">
                                        Nickname: <span style="font-weight:600;"><asp:Literal ID="litRecNickname" runat="server">-</asp:Literal></span> | 
                                        Bank: <span style="font-weight:600;"><asp:Literal ID="litRecBank" runat="server">-</asp:Literal></span>
                                    </span>
                                </div>
                                <div style="text-align: right;">
                                    <span style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Account Number</span>
                                    <span style="font-weight: 700; color: var(--text-primary); font-family: monospace;"><asp:Literal ID="litRecAccount" runat="server">-</asp:Literal></span>
                                    <span class="account-type-badge badge-current" style="background: rgba(16, 185, 129, 0.15); color: var(--accent-success); padding: 1px 6px; font-size: 0.65rem; border-radius: 4px; display: block; margin-top: 4px; width: fit-content; margin-left: auto;">Verified</span>
                                </div>
                            </asp:Panel>

                            <!-- 5. Transfer Details -->
                            <div class="form-row">
                                <label class="form-label-custom">Transfer Amount (&#8377;)</label>
                                <div class="input-group-custom" style="margin-bottom: 0.75rem;">
                                    <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                    <asp:TextBox ID="txtAmount" runat="server" CssClass="form-control-custom" placeholder="0.00" AutoPostBack="true" OnTextChanged="txtAmount_TextChanged"></asp:TextBox>
                                </div>
                                <asp:Label ID="errNetAmount" runat="server" CssClass="error-message" Visible="false">Please enter a valid transfer amount greater than zero.</asp:Label>

                                <!-- Live metrics values grid -->
                                <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem 2rem; font-size: 1.05rem; background: rgba(255,255,255,0.02); border: 1.5px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; margin-bottom: 0.75rem;">
                                    <div style="color: var(--text-secondary); font-weight: 500;">Daily Limit: 
                                        <strong style="color: var(--text-primary); font-weight: 700; font-size: 1.1rem; margin-left: 4px;"><asp:Literal ID="litRuleLimitTop" runat="server">&#8377;0.00</asp:Literal></strong>
                                    </div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Remaining Today:
                                        <strong style="color: var(--text-primary); font-weight: 700; font-size: 1.1rem; margin-left: 4px;"><asp:Literal ID="litRemainingToday" runat="server">&#8377;0.00</asp:Literal></strong>
                                    </div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Transfer Fee: 
                                        <strong style="color: var(--accent-success); font-weight: 700; font-size: 1.1rem; margin-left: 4px;">Free (&#8377;0.00)</strong>
                                    </div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Expected Debit: 
                                        <strong style="color: var(--accent-warning); font-weight: 700; font-size: 1.1rem; margin-left: 4px;"><asp:Literal ID="litExpectedDebit" runat="server">&#8377;0.00</asp:Literal></strong>
                                    </div>
                                </div>
                                <asp:Literal ID="litLimitNote" runat="server"></asp:Literal>
                            </div>

                            <div class="form-row">
                                <label class="form-label-custom">Remarks / Payment Description</label>
                                <div class="input-group-custom">
                                    <i class="fa-regular fa-comment-dots input-icon"></i>
                                    <asp:TextBox ID="txtRemarks" runat="server" CssClass="form-control-custom" placeholder="e.g. Monthly rent or utilities"></asp:TextBox>
                                </div>
                            </div>

                            <!-- 6. Pre-Validation checklist summary block -->
                            <div class="validation-checklist">
                                <h4 style="font-size: 1.05rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.9rem; letter-spacing: 0.25px;">Things to check before transfer</h4>
                                <asp:Panel ID="pnlCheckActive" runat="server" CssClass="validation-check-item val-neutral">
                                    <asp:Literal ID="litCheckActiveIcon" runat="server"><i class="fa-regular fa-circle-question"></i></asp:Literal>
                                    <span>Account Active</span>
                                </asp:Panel>
                                <asp:Panel ID="pnlCheckVerified" runat="server" CssClass="validation-check-item val-neutral">
                                    <asp:Literal ID="litCheckVerifiedIcon" runat="server"><i class="fa-regular fa-circle-question"></i></asp:Literal>
                                    <span>Beneficiary Verified</span>
                                </asp:Panel>
                                <asp:Panel ID="pnlCheckBalance" runat="server" CssClass="validation-check-item val-neutral">
                                    <asp:Literal ID="litCheckBalanceIcon" runat="server"><i class="fa-regular fa-circle-question"></i></asp:Literal>
                                    <span>Sufficient Balance</span>
                                </asp:Panel>
                                <asp:Panel ID="pnlCheckLimit" runat="server" CssClass="validation-check-item val-neutral">
                                    <asp:Literal ID="litCheckLimitIcon" runat="server"><i class="fa-regular fa-circle-question"></i></asp:Literal>
                                    <span>Daily Limit Available</span>
                                </asp:Panel>
                                <asp:Panel ID="pnlCheckMinBal" runat="server" CssClass="validation-check-item val-neutral">
                                    <asp:Literal ID="litCheckMinBalIcon" runat="server"><i class="fa-regular fa-circle-question"></i></asp:Literal>
                                    <span>Minimum Balance Maintained</span>
                                </asp:Panel>
                            </div>
                            <asp:Label ID="errNetChecklist" runat="server" CssClass="error-message" Visible="false" style="margin-top: 0.75rem;">Please resolve validation errors in the summary checklist before continuing.</asp:Label>

                            <!-- 7. Actions and buttons -->
                            <asp:Button ID="btnInitiateNetTransfer" runat="server" Text="Initiate Fund Transfer" CssClass="btn-auth-submit" style="margin-top: 0.5rem; padding: 12px 20px;" OnClick="btnInitiateNetTransfer_Click" CausesValidation="false" />
                            <div style="font-size: 0.75rem; color: var(--text-muted); text-align: center; margin-top: 0.75rem; letter-spacing: 0.25px;">
                                Transfers are irreversible after successful processing.
                            </div>
                        </asp:Panel>

                        <!-- CARD PAYMENT SECTION -->
                        <asp:Panel ID="pnlSecCardPayment" runat="server" Visible="false">
                            <h3 style="font-size: 1.2rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.25rem; display: flex; align-items: center; gap: 8px;">
                                <i class="fa-regular fa-credit-card" style="color: var(--accent-primary);"></i>
                                <span>Card Credentials (Debit or Credit)</span>
                            </h3>

                            <div style="display: grid; grid-template-columns: 2fr 1fr 1fr 1fr; gap: 1rem; margin-bottom: 1.5rem;">
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Card Number</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-credit-card input-icon"></i>
                                        <asp:TextBox ID="txtCardNumber" runat="server" CssClass="form-control-custom" placeholder="4430 0000 0000 0000" MaxLength="19"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardNumber" runat="server" CssClass="error-message" Visible="false">Please enter a valid 16-digit card number.</asp:Label>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Expiry (MM/YY)</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-calendar input-icon"></i>
                                        <asp:TextBox ID="txtExpiryDate" runat="server" CssClass="form-control-custom" placeholder="MM/YY" MaxLength="5"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardExpiry" runat="server" CssClass="error-message" Visible="false">Please enter a valid expiry date (MM/YY).</asp:Label>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">CVV</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-lock input-icon"></i>
                                        <asp:TextBox ID="txtCvv" runat="server" CssClass="form-control-custom" placeholder="123" MaxLength="3" TextMode="Password"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardCvv" runat="server" CssClass="error-message" Visible="false">Please enter a 3-digit CVV.</asp:Label>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Card PIN</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-key input-icon"></i>
                                        <asp:TextBox ID="txtCardPin" runat="server" CssClass="form-control-custom" placeholder="xxxx" MaxLength="4" TextMode="Password"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardPin" runat="server" CssClass="error-message" Visible="false">Please enter a 4-digit Card PIN.</asp:Label>
                                </div>
                            </div>

                            <h3 style="font-size: 1.2rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.25rem; display: flex; align-items: center; gap: 8px; margin-top: 2rem;">
                                <i class="fa-solid fa-user-pen" style="color: var(--accent-primary);"></i>
                                <span>Recipient / Payee Specifications</span>
                            </h3>

                            <!-- Toggle between select payee and enter account manually -->
                            <div style="display: flex; gap: 1.5rem; margin-bottom: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 12px 16px; border-radius: 10px; width: fit-content;">
                                <label style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <asp:RadioButton ID="rbCardRegistered" runat="server" GroupName="CardPayeeGroup" AutoPostBack="true" OnCheckedChanged="rbCardPayee_CheckedChanged" />
                                    <span>Select Registered Payee</span>
                                </label>
                                <label style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <asp:RadioButton ID="rbCardManual" runat="server" GroupName="CardPayeeGroup" AutoPostBack="true" OnCheckedChanged="rbCardPayee_CheckedChanged" Checked="true" />
                                    <span>Enter Account Manually</span>
                                </label>
                            </div>
                            <asp:HiddenField ID="hfCardPayeeType" runat="server" Value="manual" />

                            <!-- Registered Payee block for Card Payment -->
                            <asp:Panel ID="pnlCardRegisteredPayee" runat="server" Visible="false" style="margin-bottom: 1.5rem;">
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom">Select Registered Beneficiary</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <uc:DropDown ID="ddlCardBeneficiary" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlCardBeneficiary_SelectedIndexChanged" />
                                    </div>
                                    <asp:Label ID="errCardBeneficiary" runat="server" CssClass="error-message" Visible="false">Please select a registered beneficiary.</asp:Label>
                                </div>
                            </asp:Panel>

                            <!-- Manual Payee block for Card Payment -->
                            <asp:Panel ID="pnlCardManualPayee" runat="server" style="border: 1px solid var(--glass-border); padding: 1.5rem; border-radius: 12px; background: rgba(255,255,255,0.01); margin-bottom: 1.5rem;">
                                <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-wallet input-icon"></i>
                                            <asp:TextBox ID="txtCardDestAccount" runat="server" CssClass="form-control-custom" placeholder="Enter Account Number" AutoPostBack="true" OnTextChanged="txtCardDestAccount_TextChanged"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="errCardDestAccount" runat="server" CssClass="error-message" Visible="false">Please enter recipient account number.</asp:Label>
                                    </div>
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Confirm Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-circle-check input-icon"></i>
                                            <asp:TextBox ID="txtCardDestAccountConfirm" runat="server" CssClass="form-control-custom" placeholder="Re-enter Account Number" AutoPostBack="true" OnTextChanged="txtCardDestAccount_TextChanged"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="errCardDestAccountConfirm" runat="server" CssClass="error-message" Visible="false">Recipient Account Number and confirmation do not match.</asp:Label>
                                    </div>
                                </div>
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient Name</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <asp:TextBox ID="txtCardDestName" runat="server" CssClass="form-control-custom" placeholder="Enter Full Name" ReadOnly="true" style="opacity: 0.85; background: rgba(255, 255, 255, 0.02);"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardDestName" runat="server" CssClass="error-message" Visible="false">Recipient account verification has failed or is in progress. Please check account details.</asp:Label>
                                </div>
                            </asp:Panel>

                            <!-- Recipient Information Card for Card Payment -->
                            <asp:Panel ID="pnlCardRecipientCard" runat="server" Visible="false" CssClass="source-summary" style="background: rgba(16, 185, 129, 0.02); border-left-color: var(--accent-success); margin-bottom: 1.5rem;">
                                <div>
                                    <span style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Recipient Details</span>
                                    <strong style="color: var(--text-primary); font-size: 0.95rem;"><asp:Literal ID="litCardRecName" runat="server">-</asp:Literal></strong>
                                    <span style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-top: 2px;">
                                        Nickname: <span style="font-weight:600;"><asp:Literal ID="litCardRecNickname" runat="server">-</asp:Literal></span> | 
                                        Bank: <span style="font-weight:600;"><asp:Literal ID="litCardRecBank" runat="server">-</asp:Literal></span>
                                    </span>
                                </div>
                                <div style="text-align: right;">
                                    <span style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Account Number</span>
                                    <span style="font-weight: 700; color: var(--text-primary); font-family: monospace;"><asp:Literal ID="litCardRecAccount" runat="server">-</asp:Literal></span>
                                    <span class="account-type-badge badge-current" style="background: rgba(16, 185, 129, 0.15); color: var(--accent-success); padding: 1px 6px; font-size: 0.65rem; border-radius: 4px; display: block; margin-top: 4px; width: fit-content; margin-left: auto;">Verified</span>
                                </div>
                            </asp:Panel>

                            <div style="display: grid; grid-template-columns: 1fr; gap: 1rem; margin-bottom: 1.5rem;">
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Transfer Amount (&#8377;)</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                        <asp:TextBox ID="txtCardAmount" runat="server" CssClass="form-control-custom" placeholder="0.00"></asp:TextBox>
                                    </div>
                                    <asp:Label ID="errCardAmount" runat="server" CssClass="error-message" Visible="false">Please enter a valid transfer amount greater than zero.</asp:Label>
                                </div>
                            </div>

                            <div class="form-row">
                                <label class="form-label-custom" style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Remarks / Payment Description</label>
                                <div class="input-group-custom">
                                    <i class="fa-regular fa-comment-dots input-icon"></i>
                                    <asp:TextBox ID="txtCardRemarks" runat="server" CssClass="form-control-custom" placeholder="e.g. Purchase payment or bill settle"></asp:TextBox>
                                </div>
                            </div>

                            <asp:Button ID="btnInitiateCardTransfer" runat="server" Text="Initiate Card Transfer" CssClass="btn-auth-submit" style="margin-top: 1.5rem; padding: 12px 20px;" OnClick="btnInitiateCardTransfer_Click" CausesValidation="false" />
                            <div style="font-size: 0.75rem; color: var(--text-muted); text-align: center; margin-top: 0.75rem; letter-spacing: 0.25px;">
                                Card transactions are processed securely under standard PCI DSS regulations.
                            </div>
                        </asp:Panel>
                    </div>

                    <!-- 8. Transfer Rules Guide panel -->
                    <div style="margin-top: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.8rem; color: var(--text-secondary);">
                        <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.5rem; display: flex; align-items: center; gap: 6px;">
                            <i class="fa-solid fa-list-check" style="color: var(--accent-primary);"></i> Transfer Guidelines & Limits
                        </h4>
                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-top: 0.5rem; font-size: 0.92rem;">
                            <div>Transfer Limit: <strong style="color: var(--text-primary); font-weight: 600;"><asp:Literal ID="litRulesLimitBottom" runat="server">&#8377;50,000/day</asp:Literal></strong></div>
                            <div>Minimum Balance: <strong style="color: var(--text-primary); font-weight: 600;"><asp:Literal ID="litRulesMinBottom" runat="server">&#8377;100.00</asp:Literal></strong></div>
                            <div>Processing Time: <strong style="color: var(--text-primary); font-weight: 600;">Instant</strong></div>
                            <div>Transaction Charges: <strong style="color: var(--accent-success); font-weight: 600;">Free</strong></div>
                        </div>
                    </div>
                </div>

                <!-- Overlay Transfer Review Modal -->
                <asp:Panel ID="pnlReviewModal" runat="server" Visible="false" CssClass="modal-overlay" style="display: flex;">
                    <div class="modal-card">
                        <h2 style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                            <i class="fa-solid fa-shield-check" style="color: var(--accent-success);"></i>
                            <span>Transfer Review</span>
                        </h2>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 0.25rem;">Verify critical details below before executing the transaction.</p>
                        <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.4rem; margin-bottom: 1.5rem;"></div>

                        <div style="margin-bottom: 1.5rem;">
                            <div class="modal-row">
                                <span class="modal-label">From Account</span>
                                <span class="modal-val"><asp:Literal ID="litModalFrom" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">To Recipient</span>
                                <span class="modal-val"><asp:Literal ID="litModalTo" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Transfer Amount</span>
                                <span class="modal-val" style="color: var(--accent-success); font-size: 1.1rem;"><asp:Literal ID="litModalAmount" runat="server">&#8377;0.00</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Remarks</span>
                                <span class="modal-val"><asp:Literal ID="litModalRemarks" runat="server">N/A</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Expected Debit</span>
                                <span class="modal-val" style="color: var(--accent-warning);"><asp:Literal ID="litModalExpected" runat="server">&#8377;0.00</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Charges</span>
                                <span class="modal-val" style="color: var(--accent-success);">Free (&#8377;0.00)</span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Transfer Type</span>
                                <span class="modal-val"><asp:Literal ID="litModalType" runat="server">Internal</asp:Literal></span>
                            </div>
                            <div class="modal-row">
                                <span class="modal-label">Reference</span>
                                <span class="modal-val" style="font-size: 0.75rem; font-style: italic; color: var(--text-muted);">Generated after confirmation</span>
                            </div>
                        </div>

                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-top: 1.5rem;">
                            <asp:Button ID="btnCancelReviewModal" runat="server" Text="Cancel" CssClass="btn-auth-submit" style="height: 46px; padding: 0; background: rgba(239, 68, 68, 0.1); border: 1.5px solid rgba(239, 68, 68, 0.25); color: var(--accent-danger); font-size: 0.95rem; font-weight: 600; border-radius: 10px; cursor: pointer;" OnClick="btnCancelReviewModal_Click" CausesValidation="false" />
                            <asp:Button ID="btnConfirmExecuteTransfer" runat="server" Text="Confirm Transfer" CssClass="btn-auth-submit" style="height: 46px; padding: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); border: none; color: #fff; font-size: 0.95rem; font-weight: 600; border-radius: 10px; cursor: pointer;" OnClick="btnConfirmExecuteTransfer_Click" CausesValidation="false" />
                        </div>
                    </div>
                </asp:Panel>
            </ContentTemplate>
        </asp:UpdatePanel>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        // All Transfer workspace operations, validations, tab switching, and review modals are handled server-side in C# (Transfer.aspx.cs).
    </script>
</asp:Content>