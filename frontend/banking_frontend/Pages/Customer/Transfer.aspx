<%@ Page Title="Transfer Funds" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true"
    CodeBehind="Transfer.aspx.cs" Inherits="banking_frontend.Customer.Transfer" %>
    <%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

        <asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
            <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Transfer.css") %>" />
        </asp:Content>

        <asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
            <!-- 1. Page Header -->
            <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem;">
                <div>
                    <h1
                        style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">
                        Fund Transfer</h1>
                    <p style="color: var(--text-secondary); font-size: 0.95rem;">Securely transfer money to your
                        registered beneficiaries.</p>
                </div>
                <div>
                    <span class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i
                            class="fa-solid fa-circle-nodes"
                            style="color: var(--accent-primary); margin-right: 6px;"></i>Internal Transfer</span>
                </div>
            </div>

            <!-- Warnings for FD / Locked / Inactive Accounts -->
            <asp:Panel ID="pnlLockedWarning" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger"
                style="margin-bottom: 1.5rem;">
                <i class="fa-solid fa-circle-exclamation" style="font-size: 1.25rem;"></i>
                <div>
                    <h4 style="font-weight: 600; margin-bottom: 2px;">Transactions Blocked</h4>
                    <span><asp:Literal ID="litLockedWarningText" runat="server">Transactions are prohibited on Fixed Deposit profiles. Please select a Savings or Checking account using the top account selector to transfer funds.</asp:Literal></span>
                </div>
            </asp:Panel>

            <!-- Standard Transfer Form workspace -->
            <asp:Panel ID="pnlTransferForm" runat="server">
                <!-- 2. Transfer Context (From Account Card) -->
                <div class="source-summary" style="margin-bottom: 1.5rem;">
                    <div class="source-metric">
                        <span class="source-metric-label">Transferring From</span>
                        <span class="source-metric-value" style="color: var(--accent-primary);"><span
                                id="lblSourceAccVal">
                                <asp:Literal ID="litSourceAcc" runat="server">N/A</asp:Literal>
                            </span></span>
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

                        <asp:HiddenField ID="hfActiveTab" runat="server" ClientIDMode="Static" Value="net-banking" />

                        <!-- Switch Tabs -->
                        <div class="payment-tabs">
                            <button type="button" id="tabNetBanking" class="tab-btn active"
                                onclick="switchTransferTab('net-banking'); return false;">
                                <i class="fa-solid fa-building-columns"></i> Net Banking
                            </button>
                            <button type="button" id="tabCardPayment" class="tab-btn"
                                onclick="switchTransferTab('card-payment'); return false;">
                                <i class="fa-regular fa-credit-card"></i> Card Payment
                            </button>
                        </div>

                        <!-- Feedback Banners -->
                        <asp:Panel ID="pnlSuccess" runat="server" Visible="false"
                            CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
                            <i class="fa-solid fa-circle-check"></i>
                            <span>
                                <asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal>
                            </span>
                        </asp:Panel>
                        <asp:Panel ID="pnlError" runat="server" Visible="false"
                            CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
                            <i class="fa-solid fa-circle-exclamation"></i>
                            <span>
                                <asp:Literal ID="litErrorMsg" runat="server"></asp:Literal>
                            </span>
                        </asp:Panel>

                        <div id="secNetBanking">
                            <!-- Toggle between select payee and enter account manually -->
                            <div
                                style="display: flex; gap: 1.5rem; margin-bottom: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 12px 16px; border-radius: 10px; width: fit-content;">
                                <label
                                    style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <input type="radio" name="netPayeeType" value="registered" checked
                                        onclick="toggleNetPayeeSource('registered')" />
                                    <span>Select Registered Payee</span>
                                </label>
                                <label
                                    style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <input type="radio" name="netPayeeType" value="manual"
                                        onclick="toggleNetPayeeSource('manual')" />
                                    <span>Enter Account Manually</span>
                                </label>
                            </div>
                            <asp:HiddenField ID="hfNetPayeeType" runat="server" ClientIDMode="Static"
                                Value="registered" />

                            <!-- Registered Payee block -->
                            <div id="netRegisteredPayee">
                                <!-- 3. Recipient Selection -->
                                <div class="form-row">
                                    <label class="form-label-custom">Select Registered Beneficiary</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <uc:DropDown ID="ddlBeneficiary" runat="server" />
                                    </div>
                                    <span id="errNetBeneficiary" class="error-message" style="display:none;">Please select a registered beneficiary.</span>
                                    <div
                                        style="margin-top: 0.5rem; display: flex; justify-content: space-between; align-items: center;">
                                        <span class="p2p-limit-tag" style="margin-top: 0;">Don't see your
                                            recipient?</span>
                                        <a href="Beneficiaries.aspx"
                                            style="font-size: 0.8rem; color: var(--accent-primary); font-weight: 600; text-decoration: underline;">Manage
                                            Beneficiaries</a>
                                    </div>
                                </div>
                            </div>

                            <!-- Manual Payee block -->
                            <div id="netManualPayee"
                                style="display: none; border: 1px solid var(--glass-border); padding: 1.5rem; border-radius: 12px; background: rgba(255,255,255,0.01); margin-bottom: 1.5rem;">
                                <div
                                    style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom"
                                            style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient
                                            Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-wallet input-icon"></i>
                                            <asp:TextBox ID="txtNetDestAccount" runat="server"
                                                CssClass="form-control-custom" placeholder="Enter Account Number"
                                                ClientIDMode="Static" onkeyup="updateRecipientCardAndValidation();">
                                            </asp:TextBox>
                                        </div>
                                        <span id="errNetDestAccount" class="error-message" style="display:none;">Please enter recipient account number.</span>
                                    </div>
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom"
                                            style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Confirm
                                            Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-circle-check input-icon"></i>
                                            <asp:TextBox ID="txtNetDestAccountConfirm" runat="server"
                                                CssClass="form-control-custom" placeholder="Re-enter Account Number"
                                                ClientIDMode="Static" onpaste="return false;"
                                                onkeyup="updateRecipientCardAndValidation();"></asp:TextBox>
                                        </div>
                                        <span id="errNetDestAccountConfirm" class="error-message" style="display:none;">Recipient Account Number and confirmation do not match.</span>
                                    </div>
                                </div>
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient
                                        Name</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <asp:TextBox ID="txtNetDestName" runat="server" CssClass="form-control-custom"
                                            placeholder="Enter Full Name" ClientIDMode="Static"
                                            onkeyup="updateRecipientCardAndValidation();" Enabled="false"
                                            style="opacity: 0.7; cursor: not-allowed; background: rgba(255, 255, 255, 0.02);">
                                        </asp:TextBox>
                                    </div>
                                    <span id="errNetDestName" class="error-message" style="display:none;">Recipient account verification has failed or is in progress. Please check account details.</span>
                                </div>
                            </div>

                            <!-- 4. Recipient Information Card (Dynamic Client-side populated) -->
                            <div id="recipientCard" class="source-summary"
                                style="display: none; background: rgba(16, 185, 129, 0.02); border-left-color: var(--accent-success); margin-bottom: 1.5rem;">
                                <div>
                                    <span
                                        style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Recipient
                                        Details</span>
                                    <strong id="lblRecName"
                                        style="color: var(--text-primary); font-size: 0.95rem;">-</strong>
                                    <span
                                        style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-top: 2px;">Nickname:
                                        <span id="lblRecNickname" style="font-weight:600;">-</span> | Bank: <span
                                            id="lblRecBank" style="font-weight:600;">-</span></span>
                                </div>
                                <div style="text-align: right;">
                                    <span
                                        style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Account
                                        Number</span>
                                    <span id="lblRecAccount"
                                        style="font-weight: 700; color: var(--text-primary); font-family: monospace;">-</span>
                                    <span id="lblRecStatus" class="account-type-badge badge-current"
                                        style="background: rgba(16, 185, 129, 0.15); color: var(--accent-success); padding: 1px 6px; font-size: 0.65rem; border-radius: 4px; display: block; margin-top: 4px; width: fit-content; margin-left: auto;">Verified</span>
                                </div>
                            </div>

                            <!-- 5. Transfer Details -->
                            <div class="form-row">
                                <label class="form-label-custom">Transfer Amount (&#8377;)</label>
                                <div class="input-group-custom" style="margin-bottom: 0.75rem;">
                                    <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                    <asp:TextBox ID="txtAmount" runat="server"
                                        CssClass="form-control-custom" placeholder="0.00"
                                        onkeyup="updateLiveAmountCalculations();"></asp:TextBox>
                                </div>
                                <span id="errNetAmount" class="error-message" style="display:none;">Please enter a valid transfer amount greater than zero.</span>
                                <asp:RequiredFieldValidator ID="rfvAmount" runat="server" 
                                    ControlToValidate="txtAmount" 
                                    ErrorMessage="Transfer amount is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RangeValidator ID="rvAmount" runat="server" 
                                    ControlToValidate="txtAmount" 
                                    MinimumValue="1" 
                                    MaximumValue="10000000" 
                                    Type="Double" 
                                    ErrorMessage="Please enter a valid transfer amount of at least ₹1.00." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RangeValidator>

                                <!-- Live metrics values grid -->
                                <div
                                    style="display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem 2rem; font-size: 1.05rem; background: rgba(255,255,255,0.02); border: 1.5px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; margin-bottom: 0.75rem;">
                                    <div style="color: var(--text-secondary); font-weight: 500;">Daily Limit: <strong
                                            id="lblRuleLimitTop"
                                            style="color: var(--text-primary); font-weight: 700; font-size: 1.1rem; margin-left: 4px;">&#8377;0.00</strong>
                                    </div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Remaining Today:
                                        <strong id="lblRemainingToday"
                                            style="color: var(--text-primary); font-weight: 700; font-size: 1.1rem; margin-left: 4px;">&#8377;0.00</strong>
                                    </div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Transfer Fee: <strong
                                            style="color: var(--accent-success); font-weight: 700; font-size: 1.1rem; margin-left: 4px;">Free
                                            (&#8377;0.00)</strong></div>
                                    <div style="color: var(--text-secondary); font-weight: 500;">Expected Debit: <strong
                                            id="lblExpectedDebit"
                                            style="color: var(--accent-warning); font-weight: 700; font-size: 1.1rem; margin-left: 4px;">&#8377;0.00</strong>
                                    </div>
                                </div>
                                <asp:Literal ID="litLimitNote" runat="server"></asp:Literal>
                            </div>

                            <div class="form-row">
                                <label class="form-label-custom">Remarks / Payment Description</label>
                                <div class="input-group-custom">
                                    <i class="fa-regular fa-comment-dots input-icon"></i>
                                    <asp:TextBox ID="txtRemarks" runat="server" CssClass="form-control-custom"
                                        placeholder="e.g. Monthly rent or utilities"></asp:TextBox>
                                </div>
                            </div>

                            <!-- 6. Pre-Validation checklist summary block -->
                            <div class="validation-checklist">
                                <h4
                                    style="font-size: 1.05rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.9rem; letter-spacing: 0.25px;">
                                    Things to check before transfer</h4>
                                <div class="validation-check-item val-neutral" id="valCheckActive">
                                    <i class="fa-regular fa-circle-question"></i> Account Active
                                </div>
                                <div class="validation-check-item val-neutral" id="valCheckVerified">
                                    <i class="fa-regular fa-circle-question"></i> Beneficiary Verified
                                </div>
                                <div class="validation-check-item val-neutral" id="valCheckBalance">
                                    <i class="fa-regular fa-circle-question"></i> Sufficient Balance
                                </div>
                                <div class="validation-check-item val-neutral" id="valCheckLimit">
                                    <i class="fa-regular fa-circle-question"></i> Daily Limit Available
                                </div>
                                <div class="validation-check-item val-neutral" id="valCheckMinBal">
                                    <i class="fa-regular fa-circle-question"></i> Minimum Balance Maintained
                                </div>
                            </div>
                            <span id="errNetChecklist" class="error-message" style="display:none; margin-top: 0.75rem;">Please resolve validation errors in the summary checklist before continuing.</span>

                            <!-- 7. Actions and buttons with verification rules -->
                            <button type="button" class="btn-auth-submit"
                                style="margin-top: 0.5rem; padding: 12px 20px;"
                                onclick="openTransferReviewModal();">Initiate Fund Transfer</button>
                            <div
                                style="font-size: 0.75rem; color: var(--text-muted); text-align: center; margin-top: 0.75rem; letter-spacing: 0.25px;">
                                Transfers are irreversible after successful processing.
                            </div>

                        </div> <!-- End of secNetBanking -->

                        <!-- Card Payment Section -->
                        <div id="secCardPayment" style="display: none;">
                            <h3
                                style="font-size: 1.2rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.25rem; display: flex; align-items: center; gap: 8px;">
                                <i class="fa-regular fa-credit-card" style="color: var(--accent-primary);"></i>
                                <span>Card Credentials (Debit or Credit)</span>
                            </h3>

                            <div
                                style="display: grid; grid-template-columns: 2fr 1fr 1fr 1fr; gap: 1rem; margin-bottom: 1.5rem;">
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Card
                                        Number</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-credit-card input-icon"></i>
                                        <asp:TextBox ID="txtCardNumber" runat="server" CssClass="form-control-custom"
                                            placeholder="4430 0000 0000 0000" MaxLength="19" ClientIDMode="Static"
                                            onkeyup="formatCardNumber(this);"></asp:TextBox>
                                    </div>
                                    <span id="errCardNumber" class="error-message" style="display:none;">Please enter a valid 16-digit card number.</span>
                                    <asp:RequiredFieldValidator ID="rfvCardNumber" runat="server" 
                                        ControlToValidate="txtCardNumber" 
                                        ErrorMessage="Card number is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Expiry
                                        (MM/YY)</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-calendar input-icon"></i>
                                        <asp:TextBox ID="txtExpiryDate" runat="server" CssClass="form-control-custom"
                                            placeholder="MM/YY" MaxLength="5" ClientIDMode="Static"
                                            onkeyup="formatExpiryDate(this);"></asp:TextBox>
                                    </div>
                                    <span id="errCardExpiry" class="error-message" style="display:none;">Please enter a valid expiry date (MM/YY).</span>
                                    <asp:RequiredFieldValidator ID="rfvExpiryDate" runat="server" 
                                        ControlToValidate="txtExpiryDate" 
                                        ErrorMessage="Expiry date is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                    <asp:RegularExpressionValidator ID="revExpiryDate" runat="server" 
                                        ControlToValidate="txtExpiryDate" 
                                        ValidationExpression="^(0[1-9]|1[0-2])\/?([0-9]{2})$" 
                                        ErrorMessage="Expiry must be MM/YY." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RegularExpressionValidator>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">CVV</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-lock input-icon"></i>
                                        <asp:TextBox ID="txtCvv" runat="server" CssClass="form-control-custom"
                                            placeholder="123" MaxLength="3" TextMode="Password" ClientIDMode="Static">
                                        </asp:TextBox>
                                    </div>
                                    <span id="errCardCvv" class="error-message" style="display:none;">Please enter a 3-digit CVV.</span>
                                    <asp:RequiredFieldValidator ID="rfvCvv" runat="server" 
                                        ControlToValidate="txtCvv" 
                                        ErrorMessage="CVV is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                    <asp:RegularExpressionValidator ID="revCvv" runat="server" 
                                        ControlToValidate="txtCvv" 
                                        ValidationExpression="^\d{3}$" 
                                        ErrorMessage="CVV must be 3 digits." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RegularExpressionValidator>
                                </div>
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Card
                                        PIN</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-key input-icon"></i>
                                        <asp:TextBox ID="txtCardPin" runat="server" CssClass="form-control-custom"
                                            placeholder="xxxx" MaxLength="4" TextMode="Password" ClientIDMode="Static">
                                        </asp:TextBox>
                                    </div>
                                    <span id="errCardPin" class="error-message" style="display:none;">Please enter a 4-digit Card PIN.</span>
                                    <asp:RequiredFieldValidator ID="rfvCardPin" runat="server" 
                                        ControlToValidate="txtCardPin" 
                                        ErrorMessage="PIN is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                    <asp:RegularExpressionValidator ID="revCardPin" runat="server" 
                                        ControlToValidate="txtCardPin" 
                                        ValidationExpression="^\d{4}$" 
                                        ErrorMessage="PIN must be 4 digits." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RegularExpressionValidator>
                                </div>
                            </div>
                            <h3
                                style="font-size: 1.2rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1.25rem; display: flex; align-items: center; gap: 8px; margin-top: 2rem;">
                                <i class="fa-solid fa-user-pen" style="color: var(--accent-primary);"></i>
                                <span>Recipient / Payee Specifications</span>
                            </h3>

                            <!-- Toggle between select payee and enter account manually -->
                            <div
                                style="display: flex; gap: 1.5rem; margin-bottom: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 12px 16px; border-radius: 10px; width: fit-content;">
                                <label
                                    style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <input type="radio" name="cardPayeeType" value="registered"
                                        onclick="toggleCardPayeeSource('registered')" />
                                    <span>Select Registered Payee</span>
                                </label>
                                <label
                                    style="display: flex; align-items: center; gap: 8px; font-size: 0.88rem; color: var(--text-primary); cursor: pointer; font-weight: 500;">
                                    <input type="radio" name="cardPayeeType" value="manual" checked
                                        onclick="toggleCardPayeeSource('manual')" />
                                    <span>Enter Account Manually</span>
                                </label>
                            </div>
                            <asp:HiddenField ID="hfCardPayeeType" runat="server" ClientIDMode="Static" Value="manual" />
                            <!-- Registered Payee block for Card Payment -->
                            <div id="cardRegisteredPayee" style="display: none; margin-bottom: 1.5rem;">
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom">Select Registered Beneficiary</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <uc:DropDown ID="ddlCardBeneficiary" runat="server" />
                                    </div>
                                    <span id="errCardBeneficiary" class="error-message" style="display:none;">Please select a registered beneficiary.</span>
                                </div>
                            </div>

                            <!-- Manual Payee block for Card Payment -->
                            <div id="cardManualPayee"
                                style="border: 1px solid var(--glass-border); padding: 1.5rem; border-radius: 12px; background: rgba(255,255,255,0.01); margin-bottom: 1.5rem;">
                                <div
                                    style="display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem;">
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom"
                                            style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient
                                            Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-wallet input-icon"></i>
                                            <asp:TextBox ID="txtCardDestAccount" runat="server"
                                                CssClass="form-control-custom" placeholder="Enter Account Number"
                                                ClientIDMode="Static" onkeyup="updateCardRecipientCardAndValidation();">
                                            </asp:TextBox>
                                        </div>
                                        <span id="errCardDestAccount" class="error-message" style="display:none;">Please enter recipient account number.</span>
                                    </div>
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label class="form-label-custom"
                                            style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Confirm
                                            Account Number</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-circle-check input-icon"></i>
                                            <asp:TextBox ID="txtCardDestAccountConfirm" runat="server"
                                                CssClass="form-control-custom" placeholder="Re-enter Account Number"
                                                ClientIDMode="Static" onpaste="return false;"
                                                onkeyup="updateCardRecipientCardAndValidation();"></asp:TextBox>
                                        </div>
                                        <span id="errCardDestAccountConfirm" class="error-message" style="display:none;">Recipient Account Number and confirmation do not match.</span>
                                    </div>
                                </div>
                                <div class="form-row" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Recipient
                                        Name</label>
                                    <div class="input-group-custom">
                                        <i class="fa-regular fa-user input-icon"></i>
                                        <asp:TextBox ID="txtCardDestName" runat="server" CssClass="form-control-custom"
                                            placeholder="Enter Full Name" ClientIDMode="Static"
                                            onkeyup="updateCardRecipientCardAndValidation();" Enabled="false"
                                            style="opacity: 0.7; cursor: not-allowed; background: rgba(255, 255, 255, 0.02);">
                                        </asp:TextBox>
                                    </div>
                                    <span id="errCardDestName" class="error-message" style="display:none;">Recipient account verification has failed or is in progress. Please check account details.</span>
                                </div>
                            </div>

                            <!-- Recipient Information Card for Card Payment -->
                            <div id="cardRecipientCard" class="source-summary"
                                style="display: none; background: rgba(16, 185, 129, 0.02); border-left-color: var(--accent-success); margin-bottom: 1.5rem;">
                                <div>
                                    <span
                                        style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Recipient
                                        Details</span>
                                    <strong id="lblCardRecName"
                                        style="color: var(--text-primary); font-size: 0.95rem;">-</strong>
                                    <span
                                        style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-top: 2px;">Nickname:
                                        <span id="lblCardRecNickname" style="font-weight:600;">-</span> | Bank: <span
                                            id="lblCardRecBank" style="font-weight:600;">-</span></span>
                                </div>
                                <div style="text-align: right;">
                                    <span
                                        style="color: var(--text-secondary); font-size: 0.8rem; display: block; margin-bottom: 2px;">Account
                                        Number</span>
                                    <span id="lblCardRecAccount"
                                        style="font-weight: 700; color: var(--text-primary); font-family: monospace;">-</span>
                                    <span id="lblCardRecStatus" class="account-type-badge badge-current"
                                        style="background: rgba(16, 185, 129, 0.15); color: var(--accent-success); padding: 1px 6px; font-size: 0.65rem; border-radius: 4px; display: block; margin-top: 4px; width: fit-content; margin-left: auto;">Verified</span>
                                </div>
                            </div>

                            <div style="display: grid; grid-template-columns: 1fr; gap: 1rem; margin-bottom: 1.5rem;">
                                <div class="form-group-custom" style="margin-bottom: 0;">
                                    <label class="form-label-custom"
                                        style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Transfer
                                        Amount (&#8377;)</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-indian-rupee-sign input-icon"></i>
                                        <asp:TextBox ID="txtCardAmount" runat="server"
                                            CssClass="form-control-custom" placeholder="0.00" ClientIDMode="Static">
                                        </asp:TextBox>
                                    </div>
                                    <span id="errCardAmount" class="error-message" style="display:none;">Please enter a valid transfer amount greater than zero.</span>
                                    <asp:RequiredFieldValidator ID="rfvCardAmount" runat="server" 
                                        ControlToValidate="txtCardAmount" 
                                        ErrorMessage="Transfer amount is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                    <asp:RangeValidator ID="rvCardAmount" runat="server" 
                                        ControlToValidate="txtCardAmount" 
                                        MinimumValue="1" 
                                        MaximumValue="10000000" 
                                        Type="Double" 
                                        ErrorMessage="Please enter a valid transfer amount of at least ₹1.00." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RangeValidator>
                                </div>
                            </div>

                            <div class="form-row">
                                <label class="form-label-custom"
                                    style="font-size:0.75rem; text-transform:uppercase; color:var(--text-muted);">Remarks
                                    / Payment Description</label>
                                <div class="input-group-custom">
                                    <i class="fa-regular fa-comment-dots input-icon"></i>
                                    <asp:TextBox ID="txtCardRemarks" runat="server" CssClass="form-control-custom"
                                        placeholder="e.g. Purchase payment or bill settle" ClientIDMode="Static">
                                    </asp:TextBox>
                                </div>
                            </div>

                            <button type="button" class="btn-auth-submit"
                                style="margin-top: 1.5rem; padding: 12px 20px;"
                                onclick="openCardTransferReviewModal();">Initiate Card Transfer</button>
                            <div
                                style="font-size: 0.75rem; color: var(--text-muted); text-align: center; margin-top: 0.75rem; letter-spacing: 0.25px;">
                                Card transactions are processed securely under standard PCI DSS regulations.
                            </div>
                        </div>

                        <!-- Actual ASP.NET Submit Buttons (Triggered via modal confirm) -->
                        <asp:Button ID="btnExecuteTransfer" runat="server" OnClick="btnExecuteTransfer_Click"
                            style="display: none;" formnovalidate="formnovalidate" />
                        <asp:Button ID="btnExecuteCardTransfer" runat="server" OnClick="btnExecuteCardTransfer_Click"
                            style="display: none;" formnovalidate="formnovalidate" />
                    </div>

                    <!-- 8. Transfer Rules Guide panel -->
                    <div
                        style="margin-top: 1.5rem; background: rgba(255,255,255,0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.8rem; color: var(--text-secondary);">
                        <h4
                            style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.5rem; display: flex; align-items: center; gap: 6px;">
                            <i class="fa-solid fa-list-check" style="color: var(--accent-primary);"></i> Transfer
                            Guidelines & Limits</h4>
                        <div
                            style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-top: 0.5rem; font-size: 0.92rem;">
                            <div>Transfer Limit: <strong id="lblRulesLimitVal"
                                    style="color: var(--text-primary); font-weight: 600;">&#8377;50,000/day</strong></div>
                            <div>Minimum Balance: <strong id="lblRulesMinVal"
                                    style="color: var(--text-primary); font-weight: 600;">&#8377;100.00</strong></div>
                            <div>Processing Time: <strong
                                    style="color: var(--text-primary); font-weight: 600;">Instant</strong></div>
                            <div>Transaction Charges: <strong
                                    style="color: var(--accent-success); font-weight: 600;">Free</strong></div>
                        </div>
                    </div>
                </div>
            </asp:Panel>

            <!-- Overlay Transfer Review Modal -->
            <div id="reviewModal" class="modal-overlay">
                <div class="modal-card">
                    <h2
                        style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                        <i class="fa-solid fa-shield-check" style="color: var(--accent-success);"></i>
                        <span>Transfer Review</span>
                    </h2>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 0.25rem;">Verify critical
                        details below before executing the transaction.</p>
                    <div
                        style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.4rem; margin-bottom: 1.5rem;">
                    </div>

                    <div style="margin-bottom: 1.5rem;">
                        <div class="modal-row">
                            <span class="modal-label">From Account</span>
                            <span class="modal-val" id="modalFrom">N/A</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">To Recipient</span>
                            <span class="modal-val" id="modalTo">N/A</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Transfer Amount</span>
                            <span class="modal-val" id="modalAmount"
                                style="color: var(--accent-success); font-size: 1.1rem;">&#8377;0.00</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Remarks</span>
                            <span class="modal-val" id="modalRemarks">N/A</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Expected Debit</span>
                            <span class="modal-val" id="modalExpected"
                                style="color: var(--accent-warning);">&#8377;0.00</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Charges</span>
                            <span class="modal-val" style="color: var(--accent-success);">Free (&#8377;0.00)</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Transfer Type</span>
                            <span class="modal-val">Internal</span>
                        </div>
                        <div class="modal-row">
                            <span class="modal-label">Reference</span>
                            <span class="modal-val"
                                style="font-size: 0.75rem; font-style: italic; color: var(--text-muted);">Generated
                                after confirmation</span>
                        </div>
                    </div>

                    <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-top: 1.5rem;">
                        <button type="button" class="btn-auth-submit"
                            style="height: 46px; padding: 0; background: rgba(239, 68, 68, 0.1); border: 1.5px solid rgba(239, 68, 68, 0.25); color: var(--accent-danger); font-size: 0.95rem; font-weight: 600; border-radius: 10px; cursor: pointer; transition: all 0.2s;"
                            onclick="closeTransferReviewModal();">Cancel</button>
                        <button type="button" class="btn-auth-submit"
                            style="height: 46px; padding: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); border: none; color: #fff; font-size: 0.95rem; font-weight: 600; border-radius: 10px; cursor: pointer; transition: all 0.2s;"
                            onclick="submitActualTransfer();">Confirm Transfer</button>
                    </div>
                </div>
            </div>
        </asp:Content>

        <asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
            <script type="text/javascript">
                // Global variables initialized dynamically from code-behind:
                // srcBalance, srcMinBalance, srcLimit, srcRemaining, isSrcActive

                var jwtToken = '<%= Session["Token"] %>';
                var apiBaseUrl = '<%= System.Configuration.ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "http://localhost:5193/api/" %>';

                var netSearchTimeout = null;
                var cardSearchTimeout = null;

                document.addEventListener("DOMContentLoaded", function () {
                    // Listen on beneficiary selection dropdown change trigger
                    var selectWrapper1 = document.getElementById("<%= ddlBeneficiary.ClientID %>_wrapper");
                    if (selectWrapper1) {
                        var select1 = selectWrapper1.querySelector("select");
                        if (select1) {
                            select1.addEventListener("change", function () {
                                updateRecipientCardAndValidation();
                            });
                        }
                    }

                    var selectWrapper2 = document.getElementById("<%= ddlCardBeneficiary.ClientID %>_wrapper");
                    if (selectWrapper2) {
                        var select2 = selectWrapper2.querySelector("select");
                        if (select2) {
                            select2.addEventListener("change", function () {
                                updateCardRecipientCardAndValidation();
                            });
                        }
                    }

                    // Initial calculations
                    initLimitsAndRulesLayout();

                    // Restore active toggles
                    var hfNetPayee = document.getElementById("hfNetPayeeType");
                    if (hfNetPayee) {
                        var netPayeeType = hfNetPayee.value;
                        var radiosNet = document.getElementsByName("netPayeeType");
                        for (var i = 0; i < radiosNet.length; i++) {
                            if (radiosNet[i].value === netPayeeType) {
                                radiosNet[i].checked = true;
                            }
                        }
                        toggleNetPayeeSource(netPayeeType);
                    }

                    var hfCardPayee = document.getElementById("hfCardPayeeType");
                    if (hfCardPayee) {
                        var cardPayeeType = hfCardPayee.value;
                        var radiosCard = document.getElementsByName("cardPayeeType");
                        for (var i = 0; i < radiosCard.length; i++) {
                            if (radiosCard[i].value === cardPayeeType) {
                                radiosCard[i].checked = true;
                            }
                        }
                        toggleCardPayeeSource(cardPayeeType);
                    }

                    // Restore active tab
                    var hfActive = document.getElementById("hfActiveTab");
                    if (hfActive) {
                        var activeTab = hfActive.value;
                        switchTransferTab(activeTab);
                    }
                });

                // Initialize display values from server variables
                function initLimitsAndRulesLayout() {
                    if (typeof srcLimit !== 'undefined') {
                        var topLimit = document.getElementById("lblRuleLimitTop");
                        if (topLimit) topLimit.textContent = "\u20B9" + srcLimit.toLocaleString('en-US', { minimumFractionDigits: 2 });
                        var rulesLimit = document.getElementById("lblRulesLimitVal");
                        if (rulesLimit) rulesLimit.textContent = "\u20B9" + srcLimit.toLocaleString('en-US', { minimumFractionDigits: 0 }) + "/day";
                        var rulesMin = document.getElementById("lblRulesMinVal");
                        if (rulesMin) rulesMin.textContent = "\u20B9" + srcMinBalance.toLocaleString('en-US', { minimumFractionDigits: 2 });
                        var remToday = document.getElementById("lblRemainingToday");
                        if (remToday) remToday.textContent = "\u20B9" + srcRemaining.toLocaleString('en-US', { minimumFractionDigits: 2 });
                    }
                }

                function clearNetBankingInlineErrors() {
                    var ids = [
                        "errNetBeneficiary",
                        "errNetDestAccount",
                        "errNetDestAccountConfirm",
                        "errNetDestName",
                        "errNetAmount",
                        "errNetChecklist"
                    ];
                    ids.forEach(function (id) {
                        var el = document.getElementById(id);
                        if (el) el.style.display = "none";
                    });
                }

                function clearCardInlineErrors() {
                    var ids = [
                        "errCardNumber",
                        "errCardExpiry",
                        "errCardCvv",
                        "errCardPin",
                        "errCardBeneficiary",
                        "errCardDestAccount",
                        "errCardDestAccountConfirm",
                        "errCardDestName",
                        "errCardAmount"
                    ];
                    ids.forEach(function (id) {
                        var el = document.getElementById(id);
                        if (el) el.style.display = "none";
                    });
                }

                // Live calculation and checkmarks update
                function updateLiveAmountCalculations() {
                    clearNetBankingInlineErrors();
                    var amtInput = document.getElementById("<%= txtAmount.ClientID %>");
                    if (!amtInput) return;
                    var amount = parseFloat(amtInput.value.trim());
                    var isAmountEntered = !isNaN(amount) && amount > 0;
                    if (isNaN(amount) || amount <= 0) {
                        amount = 0;
                    }

                    var lblExpected = document.getElementById("lblExpectedDebit");
                    if (lblExpected) lblExpected.textContent = "\u20B9" + amount.toLocaleString('en-US', { minimumFractionDigits: 2 });

                    // Evaluate balance and limit constraints
                    if (typeof srcBalance !== 'undefined') {
                        if (!isAmountEntered) {
                            updateCheckmark("valCheckBalance", false, true);
                            updateCheckmark("valCheckLimit", false, true);
                            updateCheckmark("valCheckMinBal", false, true);
                        } else {
                            // Sufficient Balance Check
                            updateCheckmark("valCheckBalance", amount <= srcBalance);

                            // Daily Limit Check
                            updateCheckmark("valCheckLimit", amount <= srcRemaining);

                            // Minimum Balance Check
                            updateCheckmark("valCheckMinBal", (srcBalance - amount >= srcMinBalance));
                        }
                    }
                }

                function toggleNetPayeeSource(type) {
                    clearNetBankingInlineErrors();
                    var hf = document.getElementById("hfNetPayeeType");
                    if (hf) hf.value = type;
                    var regDiv = document.getElementById("netRegisteredPayee");
                    var manDiv = document.getElementById("netManualPayee");
                    if (regDiv && manDiv) {
                        if (type === "manual") {
                            regDiv.style.display = "none";
                            manDiv.style.display = "block";
                        } else {
                            regDiv.style.display = "block";
                            manDiv.style.display = "none";
                        }
                    }
                    if (typeof updateRecipientCardAndValidation === "function") {
                        updateRecipientCardAndValidation();
                    }
                }

                function toggleCardPayeeSource(type) {
                    clearCardInlineErrors();
                    var hf = document.getElementById("hfCardPayeeType");
                    if (hf) hf.value = type;
                    var regDiv = document.getElementById("cardRegisteredPayee");
                    var manDiv = document.getElementById("cardManualPayee");
                    if (regDiv && manDiv) {
                        if (type === "manual") {
                            regDiv.style.display = "none";
                            manDiv.style.display = "block";
                        } else {
                            regDiv.style.display = "block";
                            manDiv.style.display = "none";
                        }
                    }
                    if (typeof updateCardRecipientCardAndValidation === "function") {
                        updateCardRecipientCardAndValidation();
                    }
                }

                function verifyAccountAndPopulateCard(accNum, confirmAccNum, targetCardId, targetNameTextId, targetNameLblId, targetNickLblId, targetBankLblId, targetAccLblId, targetStatusLblId, onComplete) {
                    var card = document.getElementById(targetCardId);
                    var nameInput = document.getElementById(targetNameTextId);

                    if (!accNum || accNum !== confirmAccNum) {
                        card.style.display = "none";
                        if (nameInput) nameInput.value = "";
                        onComplete(false);
                        return;
                    }

                    var url = apiBaseUrl.replace(/\/\u20B9/, '') + '/accounts/search?accountNumber=' + encodeURIComponent(accNum);

                    fetch(url, {
                        headers: {
                            'Authorization': 'Bearer ' + jwtToken
                        }
                    })
                        .then(function (res) {
                            if (res.ok) {
                                return res.json();
                            }
                            throw new Error("Account not found");
                        })
                        .then(function (result) {
                            var data = (result && result.Success && result.Data) ? result.Data : result;

                            if (data && data.AccountNumber && data.Status === "Active") {
                                if (nameInput) nameInput.value = data.CustomerName;
                                document.getElementById(targetNameLblId).textContent = data.CustomerName;
                                document.getElementById(targetNickLblId).textContent = "Internal Transfer";
                                document.getElementById(targetBankLblId).textContent = "Apex Trust";
                                document.getElementById(targetAccLblId).textContent = "ACCTxxxx" + data.AccountNumber.substring(data.AccountNumber.length - 4);

                                var statusBadge = document.getElementById(targetStatusLblId);
                                statusBadge.textContent = "Verified";
                                statusBadge.style.background = "rgba(16, 185, 129, 0.15)";
                                statusBadge.style.color = "var(--accent-success)";

                                card.style.display = "flex";
                                onComplete(true);
                            } else {
                                card.style.display = "none";
                                if (nameInput) nameInput.value = "";
                                onComplete(false);
                            }
                        })
                        .catch(function (err) {
                            card.style.display = "none";
                            if (nameInput) nameInput.value = "";
                            onComplete(false);
                        });
                }

                function verifyRegisteredAccountAndPopulateCard(selectedValue, targetCardId, targetNameLblId, targetNickLblId, targetBankLblId, targetAccLblId, targetStatusLblId, onComplete) {
                    var card = document.getElementById(targetCardId);
                    if (!selectedValue) {
                        card.style.display = "none";
                        onComplete(false);
                        return;
                    }

                    var parts = selectedValue.split('|');
                    var accNum = parts[0];
                    var nick = parts[2];
                    var bank = parts[3];

                    var url = apiBaseUrl.replace(/\/\u20B9/, '') + '/accounts/search?accountNumber=' + encodeURIComponent(accNum);

                    fetch(url, {
                        headers: {
                            'Authorization': 'Bearer ' + jwtToken
                        }
                    })
                        .then(function (res) {
                            if (res.ok) {
                                return res.json();
                            }
                            throw new Error("Account not found");
                        })
                        .then(function (result) {
                            var data = (result && result.Success && result.Data) ? result.Data : result;

                            if (data && data.AccountNumber && data.Status === "Active") {
                                document.getElementById(targetNameLblId).textContent = data.CustomerName;
                                document.getElementById(targetNickLblId).textContent = nick;
                                document.getElementById(targetBankLblId).textContent = bank;
                                document.getElementById(targetAccLblId).textContent = "ACCTxxxx" + data.AccountNumber.substring(data.AccountNumber.length - 4);

                                var statusBadge = document.getElementById(targetStatusLblId);
                                statusBadge.textContent = "Verified";
                                statusBadge.style.background = "rgba(16, 185, 129, 0.15)";
                                statusBadge.style.color = "var(--accent-success)";

                                card.style.display = "flex";
                                onComplete(true);
                            } else {
                                card.style.display = "none";
                                onComplete(false);
                            }
                        })
                        .catch(function (err) {
                            card.style.display = "none";
                            onComplete(false);
                        });
                }

                function updateRecipientCardAndValidation() {
                    var hfNet = document.getElementById("hfNetPayeeType");
                    if (!hfNet) return;
                    var netPayeeType = hfNet.value;

                    if (netSearchTimeout) {
                        clearTimeout(netSearchTimeout);
                    }

                    if (netPayeeType === "manual") {
                        var destAcc = document.getElementById("txtNetDestAccount").value.trim();
                        var destAccConfirm = document.getElementById("txtNetDestAccountConfirm").value.trim();

                        netSearchTimeout = setTimeout(function () {
                            verifyAccountAndPopulateCard(
                                destAcc, destAccConfirm,
                                "recipientCard", "txtNetDestName", "lblRecName", "lblRecNickname", "lblRecBank", "lblRecAccount", "lblRecStatus",
                                function (pass) {
                                    updateCheckmark("valCheckVerified", pass);
                                }
                            );
                        }, 300);
                    } else {
                        var selectWrapper = document.getElementById("<%= ddlBeneficiary.ClientID %>_wrapper");
                        if (!selectWrapper) return;
                        var select = selectWrapper.querySelector("select");
                        var val = select.value;

                        netSearchTimeout = setTimeout(function () {
                            verifyRegisteredAccountAndPopulateCard(
                                val, "recipientCard", "lblRecName", "lblRecNickname", "lblRecBank", "lblRecAccount", "lblRecStatus",
                                function (pass) {
                                    updateCheckmark("valCheckVerified", pass);
                                }
                            );
                        }, 100);
                    }

                    // Check active status
                    if (typeof isSrcActive !== 'undefined') {
                        updateCheckmark("valCheckActive", isSrcActive);
                    }

                    updateLiveAmountCalculations();
                }

                function updateCardRecipientCardAndValidation() {
                    var hfCard = document.getElementById("hfCardPayeeType");
                    if (!hfCard) return;
                    var cardPayeeType = hfCard.value;

                    if (cardSearchTimeout) {
                        clearTimeout(cardSearchTimeout);
                    }

                    if (cardPayeeType === "manual") {
                        var destAcc = document.getElementById("txtCardDestAccount").value.trim();
                        var destAccConfirm = document.getElementById("txtCardDestAccountConfirm").value.trim();

                        cardSearchTimeout = setTimeout(function () {
                            verifyAccountAndPopulateCard(
                                destAcc, destAccConfirm,
                                "cardRecipientCard", "txtCardDestName", "lblCardRecName", "lblCardRecNickname", "lblCardRecBank", "lblCardRecAccount", "lblCardRecStatus",
                                function (pass) {
                                    // Completion callback
                                }
                            );
                        }, 300);
                    } else {
                        var selectWrapper = document.getElementById("<%= ddlCardBeneficiary.ClientID %>_wrapper");
                        if (!selectWrapper) return;
                        var select = selectWrapper.querySelector("select");
                        var val = select.value;

                        cardSearchTimeout = setTimeout(function () {
                            verifyRegisteredAccountAndPopulateCard(
                                val, "cardRecipientCard", "lblCardRecName", "lblCardRecNickname", "lblCardRecBank", "lblCardRecAccount", "lblCardRecStatus",
                                function (pass) {
                                    // Completion callback
                                }
                            );
                        }, 100);
                    }
                }

                function updateCheckmark(elemId, pass, neutral = false) {
                    var item = document.getElementById(elemId);
                    if (!item) return;

                    var icon = item.querySelector("i");
                    item.classList.remove("val-neutral", "val-pass", "val-fail");

                    if (neutral) {
                        item.classList.add("val-neutral");
                        if (icon) icon.className = "fa-regular fa-circle-question";
                    } else if (pass) {
                        item.classList.add("val-pass");
                        if (icon) icon.className = "fa-solid fa-circle-check";
                    } else {
                        item.classList.add("val-fail");
                        if (icon) icon.className = "fa-solid fa-circle-exclamation";
                    }
                }

                // Modal Action managers
                function openTransferReviewModal() {
                    clearNetBankingInlineErrors();
                    var hasError = false;

                    var destAcc = "";
                    var destName = "";
                    var netPayeeType = document.getElementById("hfNetPayeeType").value;
                    if (netPayeeType === "manual") {
                        var acc = document.getElementById("txtNetDestAccount").value.trim();
                        var accConfirm = document.getElementById("txtNetDestAccountConfirm").value.trim();
                        var name = document.getElementById("txtNetDestName").value.trim();

                        if (!acc) {
                            var el = document.getElementById("errNetDestAccount");
                            if (el) { el.textContent = "Please enter recipient account number."; el.style.display = "block"; }
                            hasError = true;
                        }
                        if (!accConfirm || acc !== accConfirm) {
                            var el = document.getElementById("errNetDestAccountConfirm");
                            if (el) { el.textContent = "Recipient Account Number and confirmation do not match."; el.style.display = "block"; }
                            hasError = true;
                        }
                        var verifiedCard = document.getElementById("recipientCard");
                        if (!verifiedCard || verifiedCard.style.display === "none" || !name) {
                            var el = document.getElementById("errNetDestName");
                            if (el) { el.textContent = "Recipient account verification has failed or is in progress. Please check account details."; el.style.display = "block"; }
                            hasError = true;
                        }
                        destAcc = acc;
                        destName = name;
                    } else {
                        var selectWrapper = document.getElementById("<%= ddlBeneficiary.ClientID %>_wrapper");
                        var select = selectWrapper ? selectWrapper.querySelector("select") : null;
                        var val = select ? select.value : "";
                        if (!val) {
                            var el = document.getElementById("errNetBeneficiary");
                            if (el) { el.textContent = "Please select a registered beneficiary."; el.style.display = "block"; }
                            hasError = true;
                        } else {
                            var parts = val.split('|');
                            destAcc = parts[0];
                            destName = parts[1];
                        }
                    }

                    var amtInput = document.getElementById("<%= txtAmount.ClientID %>");
                    var amount = parseFloat(amtInput.value.trim());
                    if (isNaN(amount) || amount <= 0) {
                        var el = document.getElementById("errNetAmount");
                        if (el) { el.textContent = "Please enter a valid transfer amount greater than zero."; el.style.display = "block"; }
                        hasError = true;
                    }

                    // Check if source account is active
                    if (typeof isSrcActive !== 'undefined' && !isSrcActive) {
                        var el = document.getElementById("errNetChecklist");
                        if (el) { 
                            el.textContent = "The account you have selected is closed or freezed, so please make sure that to select an active account.";
                            el.style.display = "block"; 
                        }
                        hasError = true;
                    }

                    // Check if any rule failed in the checklist
                    var failures = document.querySelectorAll(".validation-checklist .val-fail, .validation-checklist .val-neutral");
                    if (failures.length > 0) {
                        var el = document.getElementById("errNetChecklist");
                        if (el && !hasError) { 
                            el.textContent = "Please resolve all requirement checks above before proceeding.";
                            el.style.display = "block"; 
                        }
                        hasError = true;
                    }

                    if (hasError) {
                        return;
                    }

                    var remarksInput = document.getElementById("<%= txtRemarks.ClientID %>");

                    document.getElementById("modalFrom").textContent = document.getElementById("lblSourceAccVal").textContent;
                    document.getElementById("modalTo").textContent = destName + " (" + destAcc + ")";
                    document.getElementById("modalAmount").textContent = "\u20B9" + amount.toLocaleString('en-US', { minimumFractionDigits: 2 });
                    document.getElementById("modalRemarks").textContent = (remarksInput && remarksInput.value.trim()) ? remarksInput.value.trim() : "P2P Fund Transfer";
                    document.getElementById("modalExpected").textContent = "\u20B9" + amount.toLocaleString('en-US', { minimumFractionDigits: 2 });

                    document.getElementById("reviewModal").setAttribute("data-transfer-type", "netbanking");
                    document.getElementById("reviewModal").style.display = "flex";
                }

                function openCardTransferReviewModal() {
                    clearCardInlineErrors();
                    var hasError = false;

                    var cardNum = document.getElementById("txtCardNumber").value.trim();
                    var expiry = document.getElementById("txtExpiryDate").value.trim();
                    var cvv = document.getElementById("txtCvv").value.trim();
                    var pin = document.getElementById("txtCardPin").value.trim();

                    var destAcc = "";
                    var destAccConfirm = "";
                    var destName = "";
                    var cardPayeeType = document.getElementById("hfCardPayeeType").value;

                    if (!cardNum || cardNum.replace(/\s+/g, '').length < 12) {
                        var el = document.getElementById("errCardNumber");
                        if (el) { el.textContent = "Please enter a valid 16-digit card number."; el.style.display = "block"; }
                        hasError = true;
                    }
                    if (!expiry || !expiry.includes("/")) {
                        var el = document.getElementById("errCardExpiry");
                        if (el) { el.textContent = "Please enter a valid expiry date (MM/YY)."; el.style.display = "block"; }
                        hasError = true;
                    }
                    if (cvv.length !== 3) {
                        var el = document.getElementById("errCardCvv");
                        if (el) { el.textContent = "Please enter a 3-digit CVV."; el.style.display = "block"; }
                        hasError = true;
                    }
                    if (pin.length !== 4) {
                        var el = document.getElementById("errCardPin");
                        if (el) { el.textContent = "Please enter a 4-digit Card PIN."; el.style.display = "block"; }
                        hasError = true;
                    }

                    if (cardPayeeType === "registered") {
                        var selectWrapper = document.getElementById("<%= ddlCardBeneficiary.ClientID %>_wrapper");
                        var select = selectWrapper ? selectWrapper.querySelector("select") : null;
                        var val = select ? select.value : "";
                        if (!val) {
                            var el = document.getElementById("errCardBeneficiary");
                            if (el) { el.textContent = "Please select a registered beneficiary."; el.style.display = "block"; }
                            hasError = true;
                        } else {
                            var parts = val.split('|');
                            destAcc = parts[0];
                            destAccConfirm = parts[0];
                            destName = parts[1];
                        }
                    } else {
                        destAcc = document.getElementById("txtCardDestAccount").value.trim();
                        destAccConfirm = document.getElementById("txtCardDestAccountConfirm").value.trim();
                        destName = document.getElementById("txtCardDestName").value.trim();

                        if (!destAcc) {
                            var el = document.getElementById("errCardDestAccount");
                            if (el) { el.textContent = "Please enter recipient account number."; el.style.display = "block"; }
                            hasError = true;
                        }
                        if (!destAccConfirm || destAcc !== destAccConfirm) {
                            var el = document.getElementById("errCardDestAccountConfirm");
                            if (el) { el.textContent = "Recipient Account Number and confirmation do not match."; el.style.display = "block"; }
                            hasError = true;
                        }
                        var verifiedCard = document.getElementById("cardRecipientCard");
                        if (!verifiedCard || verifiedCard.style.display === "none" || !destName) {
                            var el = document.getElementById("errCardDestName");
                            if (el) { el.textContent = "Recipient account verification has failed or is in progress. Please check account details."; el.style.display = "block"; }
                            hasError = true;
                        }
                    }

                    var amountStr = document.getElementById("txtCardAmount").value.trim();
                    var remarks = document.getElementById("txtCardRemarks").value.trim();
                    var amount = parseFloat(amountStr);
                    if (isNaN(amount) || amount <= 0) {
                        var el = document.getElementById("errCardAmount");
                        if (el) { el.textContent = "Please enter a valid transfer amount greater than zero."; el.style.display = "block"; }
                        hasError = true;
                    }

                    // Check if source account is active
                    if (typeof isSrcActive !== 'undefined' && !isSrcActive) {
                        var el = document.getElementById("errCardAmount");
                        if (el) { 
                            el.textContent = "The account you have selected is closed or freezed, so please make sure that to select an active account.";
                            el.style.display = "block"; 
                        }
                        hasError = true;
                    }

                    if (hasError) {
                        return;
                    }

                    // Populate Review Modal details
                    var cleanCard = cardNum.replace(/\s+/g, '');
                    document.getElementById("modalFrom").textContent = "Card ending in " + cleanCard.substring(cleanCard.length - 4);
                    document.getElementById("modalTo").textContent = destName + " (" + destAcc + ")";
                    document.getElementById("modalAmount").textContent = "\u20B9" + amount.toLocaleString('en-US', { minimumFractionDigits: 2 });
                    document.getElementById("modalRemarks").textContent = remarks ? remarks : "Card Transfer Payment";
                    document.getElementById("modalExpected").textContent = "\u20B9" + amount.toLocaleString('en-US', { minimumFractionDigits: 2 });

                    document.getElementById("reviewModal").setAttribute("data-transfer-type", "card");
                    document.getElementById("reviewModal").style.display = "flex";
                }

                function closeTransferReviewModal() {
                    document.getElementById("reviewModal").style.display = "none";
                }

                function submitActualTransfer() {
                    var transferType = document.getElementById("reviewModal").getAttribute("data-transfer-type");
                    if (transferType === "card") {
                        document.getElementById("<%= btnExecuteCardTransfer.ClientID %>").click();
                    } else {
                        document.getElementById("<%= btnExecuteTransfer.ClientID %>").click();
                    }
                }

                function switchTransferTab(tab) {
                    var hf = document.getElementById("hfActiveTab");
                    if (hf) hf.value = tab;

                    var btnNet = document.getElementById("tabNetBanking");
                    var btnCard = document.getElementById("tabCardPayment");

                    var secNet = document.getElementById("secNetBanking");
                    var secCard = document.getElementById("secCardPayment");

                    if (btnNet && btnCard && secNet && secCard) {
                        if (tab === "card-payment") {
                            btnNet.classList.remove("active");
                            btnCard.classList.add("active");
                            secNet.style.display = "none";
                            secCard.style.display = "block";
                        } else {
                            btnNet.classList.add("active");
                            btnCard.classList.remove("active");
                            secNet.style.display = "block";
                            secCard.style.display = "none";
                        }
                    }
                }

                function formatCardNumber(input) {
                    var val = input.value.replace(/\s+/g, '').replace(/[^0-9]/gi, '');
                    var matches = val.match(/\d{4,16}/g);
                    var match = matches && matches[0] || '';
                    var parts = [];
                    for (var i = 0, len = match.length; i < len; i += 4) {
                        parts.push(match.substring(i, i + 4));
                    }
                    if (parts.length > 0) {
                        input.value = parts.join(' ');
                    } else {
                        input.value = val;
                    }
                }

                function formatExpiryDate(input) {
                    var val = input.value.replace(/\D/g, '');
                    if (val.length >= 2) {
                        input.value = val.substring(0, 2) + '/' + val.substring(2, 4);
                    } else {
                        input.value = val;
                    }
                }
            </script>
        </asp:Content>