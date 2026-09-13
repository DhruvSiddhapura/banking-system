<%@ Page Title="Recipient Beneficiaries" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Beneficiaries.aspx.cs" Inherits="banking_frontend.Customer.Beneficiaries" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Customer/Beneficiaries.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <!-- 1. Page Header -->
    <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 1.5rem; flex-wrap: wrap; margin-bottom: 1.5rem;">
        <div>
            <h1 style="font-size: 2rem; background: linear-gradient(135deg, var(--text-primary) 60%, var(--text-secondary)); -webkit-background-clip: text; -webkit-text-fill-color: transparent; margin-bottom: 0.25rem;">Recipient Beneficiaries</h1>
            <p style="color: var(--text-secondary); font-size: 0.95rem;">Manage trusted recipients for secure fund transfers.</p>
        </div>
        <div style="display: flex; gap: 1rem; align-items: center; flex-wrap: wrap;">
            <button type="button" class="btn-auth-submit no-loader" data-no-loader="true" style="padding: 8px 18px; font-size: 0.88rem; width: auto; min-width: auto; height: 38px; margin: 0; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover)); border: none; cursor: pointer;" onclick="openAddRecipientModal();">
                + Add Recipient
            </button>
            <div class="counter-badges-row">
                <div class="counter-pill" style="border-color: rgba(37,99,235,0.2);"><i class="fa-solid fa-users" style="color: var(--accent-primary); margin-right: 6px;"></i><asp:Literal ID="litTotalCountHeader" runat="server">0 Beneficiaries</asp:Literal></div>
                <div class="counter-pill" style="border-color: rgba(16,185,129,0.2);"><i class="fa-solid fa-circle-check" style="color: var(--accent-success); margin-right: 6px;"></i><asp:Literal ID="litActiveCountHeader" runat="server">0 Active</asp:Literal></div>
                <div class="counter-pill"><asp:Literal ID="litInactiveCountHeader" runat="server">0 Inactive</asp:Literal></div>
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

    <!-- 2. Beneficiary Summary -->
    <div class="beneficiary-summary-bar">
        <div class="summary-metric">
            <span class="summary-metric-label">Registered Recipients</span>
            <span class="summary-metric-value" style="color: var(--text-primary);"><asp:Literal ID="litRegisteredCount" runat="server">0</asp:Literal></span>
        </div>
        <div class="summary-metric">
            <span class="summary-metric-label">Internal Payees</span>
            <span class="summary-metric-value" style="color: var(--accent-primary);"><asp:Literal ID="litInternalCount" runat="server">0</asp:Literal></span>
        </div>
        <div class="summary-metric">
            <span class="summary-metric-label">Recently Added</span>
            <span class="summary-metric-value" style="color: var(--accent-success); font-size: 1rem; font-weight: 600;"><asp:Literal ID="litPrimaryName" runat="server">None</asp:Literal></span>
        </div>
        <div class="summary-metric">
            <span class="summary-metric-label">Last Added</span>
            <span class="summary-metric-value" style="font-size: 1rem; font-weight: 600;"><asp:Literal ID="litLastAddedDate" runat="server">N/A</asp:Literal></span>
        </div>
    </div>

    <!-- 3. Registered Beneficiaries Grid -->
    <div class="beneficiary-cards-grid">
        <asp:Repeater ID="rptBeneficiaries" runat="server" OnItemCommand="rptBeneficiaries_ItemCommand">
            <ItemTemplate>
                <div class='<%# Eval("IsSelected").ToString() == "True" ? "beneficiary-card-custom selected-card" : "beneficiary-card-custom" %>' onclick="this.querySelector('.select-btn-trigger').click();" style="position: relative;">
                    <div style="display: flex; align-items: center; gap: 1.25rem; padding-right: 90px;">
                        <div class="contact-avatar-bubble">
                            <%# Eval("BeneficiaryName").ToString().Substring(0, 1) %>
                        </div>
                        <div>
                            <strong style="color: var(--text-primary); font-size: 1.1rem; display: block; margin-bottom: 4px;">
                                <%# Eval("Nickname") %>
                            </strong>
                            <span style="color: var(--text-secondary); font-size: 0.88rem; display: block; margin-bottom: 2px;">
                                <%# Eval("BeneficiaryName") %>
                            </span>
                            <span style="color: var(--text-muted); font-size: 0.8rem; font-family: monospace; display: block;">
                                Acc: <%# Eval("AccountNumber").ToString().Length > 4 ? Eval("AccountNumber").ToString().Substring(0, 3) + "..." + Eval("AccountNumber").ToString().Substring(Eval("AccountNumber").ToString().Length - 4) : "xxxx" %>
                            </span>
                        </div>
                    </div>
                    
                    <!-- Upper right corner badge -->
                    <span class='<%# Eval("IsActive").ToString() == "True" ? "account-type-badge badge-active" : "account-type-badge badge-inactive" %>' style="position: absolute; top: 1.25rem; right: 1.5rem; font-size: 0.72rem; padding: 4px 8px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.5px;">
                        <%# Eval("IsActive").ToString() == "True" ? "Active" : "Inactive" %>
                    </span>
                    
                    <!-- Bottom right corner link -->
                    <div style="position: absolute; bottom: 1.25rem; right: 1.5rem;">
                        <asp:LinkButton ID="btnSelect" runat="server" CssClass="select-btn-trigger" style="display:none;" CommandName="ViewDetails" CommandArgument='<%# Eval("BeneficiaryId") %>' />
                        <span style="font-size: 0.85rem; color: var(--accent-primary); font-weight: 600; cursor: pointer;">View details &rarr;</span>
                    </div>
                </div>
            </ItemTemplate>
        </asp:Repeater>
    </div>

    <!-- If no beneficiaries are registered -->
    <asp:PlaceHolder ID="phEmptyState" runat="server" Visible="false">
        <div style="text-align: center; padding: 3rem; background: var(--glass-bg); border: 1px solid var(--glass-border); border-radius: 16px; margin-top: 1.5rem;">
            <i class="fa-solid fa-users-slash" style="font-size: 3rem; color: var(--text-muted); margin-bottom: 1rem;"></i>
            <h3 style="color: var(--text-primary); font-size: 1.2rem; margin-bottom: 0.5rem;">No Trusted Recipients Found</h3>
            <p style="color: var(--text-secondary); font-size: 0.88rem; margin-bottom: 1.5rem;">Add your first peer-to-peer recipient below to unlock transfers.</p>
        </div>
    </asp:PlaceHolder>

    <!-- Selected Beneficiary Workspace details (sections 4-5) -->
    <asp:PlaceHolder ID="phSelectedBeneficiary" runat="server" Visible="false">
        <div class="selected-beneficiary-workspace">
            <h2 style="font-size: 1.35rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 0.5rem;">
                <i class="fa-solid fa-user-gear" style="color: var(--accent-primary);"></i>
                <span>Trusted Recipient Workspace</span>
            </h2>
            <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1.75rem;">Modify metadata configurations or initiate peer shortcuts for the selected trusted context.</p>

            <div class="workspace-grid">
                <!-- 4. Selected Beneficiary Details -->
                <div class="workspace-section-box">
                    <h3 class="workspace-section-title"><i class="fa-solid fa-address-card"></i> Recipient Profile</h3>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Full Name</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelName" runat="server">N/A</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Nickname</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelNickname" runat="server">N/A</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Account Number</span>
                        <div style="display: inline-flex; align-items: center; gap: 8px;">
                            <span id="spnSelAccount" class="workspace-data-value maskable-number" style="font-family: monospace;">
                                <asp:Literal ID="litSelAccount" runat="server">N/A</asp:Literal>
                            </span>
                            <button type="button" id="btnRevealAccount" runat="server" class="btn-reveal-hold" data-target="spnSelAccount" ClientIDMode="Static">
                                <i class="fa-solid fa-eye"></i> Hold to reveal
                            </button>
                        </div>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Transfer Type</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelType" runat="server">Internal</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Routing Bank</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelBank" runat="server">Apex Trust</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Added Date</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelAdded" runat="server">N/A</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Verification Status</span>
                        <span class="workspace-data-value" style="color: var(--accent-success);"><asp:Literal ID="litSelStatus" runat="server">Verified</asp:Literal></span>
                    </div>
                    <div class="workspace-data-row">
                        <span class="workspace-data-label">Last Checked</span>
                        <span class="workspace-data-value"><asp:Literal ID="litSelUpdated" runat="server">Today</asp:Literal></span>
                    </div>
                </div>

                <!-- 5. Beneficiary Actions -->
                <div class="workspace-section-box" style="display: flex; flex-direction: column; justify-content: space-between;">
                    <div>
                        <h3 class="workspace-section-title"><i class="fa-solid fa-hand-holding-hand"></i> Recipient Actions</h3>
                        
                        <!-- Inline Rename Nickname -->
                        <div class="form-group-custom" style="margin-bottom: 1.25rem;">
                            <label style="font-size: 0.95rem; color: var(--text-primary); display: block; margin-bottom: 0.6rem; font-weight: 600;">Rename Recipient Nickname</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-pen-clip input-icon"></i>
                                <asp:TextBox ID="txtRenameNickname" runat="server" CssClass="form-control-custom" placeholder="e.g. Rahul Personal" style="padding-right: 60px;"></asp:TextBox>
                                <asp:Button ID="btnRename" runat="server" Text="Save" CssClass="btn-auth-submit" style="position: absolute; right: 0; top: 0; bottom: 0; padding: 0 15px; font-size: 0.8rem; width: auto; min-width: auto; border-radius: 0 8px 8px 0;" OnClick="btnRename_Click" ValidationGroup="RenameGroup" formnovalidate="formnovalidate" />
                            </div>
                            <asp:RequiredFieldValidator ID="rfvRenameNickname" runat="server" 
                                ControlToValidate="txtRenameNickname" 
                                ValidationGroup="RenameGroup"
                                ErrorMessage="Nickname is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                        </div>
                    </div>

                    <div style="display: flex; flex-direction: column; gap: 0.5rem;">
                        <asp:Button ID="btnTransfer" runat="server" Text="Transfer Money Now" CssClass="btn-auth-submit" style="padding: 10px; background: linear-gradient(135deg, var(--accent-primary), var(--accent-hover));" OnClick="btnTransfer_Click" CausesValidation="false" />
                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem; margin-top: 0.25rem;">
                            <asp:Button ID="btnToggleStatus" runat="server" Text="Deactivate" CssClass="btn-auth-submit" style="background: rgba(245, 158, 11, 0.1); border: 1px solid rgba(245, 158, 11, 0.2); color: var(--accent-warning); padding: 10px; margin-top: 0;" OnClick="btnToggleStatus_Click" CausesValidation="false" />
                            <asp:Button ID="btnRemove" runat="server" Text="Remove Payee" CssClass="btn-auth-submit" style="background: rgba(239, 68, 68, 0.1); border: 1px solid rgba(239, 68, 68, 0.2); color: var(--accent-danger); padding: 10px;" OnClick="btnRemove_Click" CausesValidation="false" />
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </asp:PlaceHolder>

    <!-- Add Beneficiary Modal Dialogue Box -->
    <asp:Panel ID="pnlAddBeneficiaryModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 520px; box-shadow: var(--shadow-lg); position: relative; max-height: 90vh; overflow-y: auto;">
            <asp:UpdatePanel ID="updAddBeneficiaryModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <!-- Close Button -->
                    <button type="button" class="no-loader" data-no-loader="true" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeAddRecipientModal();">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-user-plus" style="color: var(--accent-primary);"></i>
                        <span>Register a New Trusted Recipient</span>
                    </h3>
                    <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Establish verified linkages to checkings or savings accounts within the Apex Trust network.</p>
                    
                    <div style="border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.6rem; margin-bottom: 1.5rem;"></div>

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <!-- Bank Name -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Bank Name</label>
                            <span style="font-size: 1.1rem; font-weight: 600; color: var(--accent-primary); display: flex; align-items: center; gap: 8px; padding: 0.25rem 0;">
                                <i class="fa-solid fa-building-columns"></i>
                                <span>Apex Trust</span>
                            </span>
                        </div>

                        <!-- IFSC Code -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">IFSC Code</label>
                            <div class="input-group-custom">
                                <i class="fa-solid fa-code input-icon"></i>
                                <asp:TextBox ID="txtAddIFSC" runat="server" CssClass="form-control-custom" placeholder="e.g. BNSY0000001" AutoPostBack="true" OnTextChanged="txtAddIFSC_TextChanged" data-no-loader="true"></asp:TextBox>
                            </div>
                            <span id="ifscError" class="error-message" style="display:none;"></span>
                            <asp:Label ID="lblIfscError" runat="server" CssClass="error-message" Visible="false"></asp:Label>
                        </div>

                        <!-- Dynamic Branch / City Details Display -->
                        <asp:Panel ID="pnlBranchDetailsDisplay" runat="server" Visible="false" style="background: rgba(255, 255, 255, 0.02); border: 1px dashed var(--glass-border); padding: 0.75rem 1rem; border-radius: 8px; font-size: 0.88rem;">
                            <div style="display:flex; justify-content:space-between; margin-bottom:4px;">
                                <span style="color:var(--text-secondary); font-weight:500;">Branch Name:</span>
                                <strong style="color:var(--text-primary);"><asp:Literal ID="litBranchNameDisplay" runat="server"></asp:Literal></strong>
                            </div>
                            <div style="display:flex; justify-content:space-between;">
                                <span style="color:var(--text-secondary); font-weight:500;">City:</span>
                                <strong style="color:var(--text-primary);"><asp:Literal ID="litBranchCityDisplay" runat="server"></asp:Literal></strong>
                            </div>
                        </asp:Panel>

                        <!-- Account Number -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Account Number</label>
                            <div class="input-group-custom">
                                <i class="fa-regular fa-credit-card input-icon"></i>
                                <asp:TextBox ID="txtAddAccountNumber" runat="server" CssClass="form-control-custom" placeholder="e.g. 1000234509"></asp:TextBox>
                            </div>
                            <span id="accountNumberError" class="error-message" style="display:none;"></span>
                            <asp:Label ID="lblAccountNumberError" runat="server" CssClass="error-message" Visible="false"></asp:Label>
                        </div>

                        <!-- Confirm Account Number -->
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Confirm Account Number</label>
                            <div class="input-group-custom">
                                <i class="fa-regular fa-credit-card input-icon"></i>
                                <asp:TextBox ID="txtAddConfirmAccountNumber" runat="server" CssClass="form-control-custom" placeholder="e.g. 1000234509"></asp:TextBox>
                            </div>
                            <span id="confirmAccountNumberError" class="error-message" style="display:none;"></span>
                            <asp:Label ID="lblConfirmAccountNumberError" runat="server" CssClass="error-message" Visible="false"></asp:Label>
                        </div>

                        <!-- Nickname & Payee Full Name (Horizontal layout) -->
                        <div style="display:grid; grid-template-columns: 1fr 1fr; gap:1rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Custom Alias / Nickname</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-pen-fancy input-icon"></i>
                                    <asp:TextBox ID="txtAddNickname" runat="server" CssClass="form-control-custom" placeholder="e.g. Landlord"></asp:TextBox>
                                </div>
                                <span id="nicknameError" class="error-message" style="display:none;"></span>
                                <asp:Label ID="lblNicknameError" runat="server" CssClass="error-message" Visible="false"></asp:Label>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-muted); display:block; margin-bottom:6px; font-weight:600; text-transform:uppercase;">Payee Full Name</label>
                                <div class="input-group-custom">
                                    <i class="fa-solid fa-user input-icon"></i>
                                    <asp:TextBox ID="txtAddFullName" runat="server" CssClass="form-control-custom" placeholder="e.g. Rahul Kumar"></asp:TextBox>
                                </div>
                                <span id="fullNameError" class="error-message" style="display:none;"></span>
                                <asp:Label ID="lblFullNameError" runat="server" CssClass="error-message" Visible="false"></asp:Label>
                            </div>
                        </div>
                    </div>

                    <!-- Verify and Submit Actions -->
                    <div style="display:flex; flex-direction:column; gap:0.75rem;">
                        <asp:Button ID="btnVerifyAccount" runat="server" Text="Verify Account" CssClass="btn-verify-custom no-loader" data-no-loader="true" OnClick="btnVerifyAccount_Click" ValidationGroup="AddBeneficiaryGroup" formnovalidate="formnovalidate" />
                        <asp:Button ID="btnConfirmAdd" runat="server" Text="Add Beneficiary" CssClass="btn-auth-submit no-loader" data-no-loader="true" style="padding: 10px; font-weight: 600; height: 42px; width:100%; margin-top:0;" Visible="false" OnClick="btnConfirmAdd_Click" ValidationGroup="AddBeneficiaryGroup" formnovalidate="formnovalidate" />
                    </div>

                    <!-- Live verification search details preview card -->
                    <asp:Panel ID="pnlVerifyPreview" runat="server" Visible="false" class="verify-preview-box" style="margin-top: 1.25rem;">
                        <div>
                            <span style="color: var(--text-secondary); font-size: 0.72rem; display: block; text-transform: uppercase;">Holder Name</span>
                            <strong><asp:Literal ID="litPreviewHolder" runat="server"></asp:Literal></strong>
                        </div>
                        <div>
                            <span style="color: var(--text-secondary); font-size: 0.72rem; display: block; text-transform: uppercase;">Account Type</span>
                            <strong><asp:Literal ID="litPreviewType" runat="server"></asp:Literal></strong>
                        </div>
                        <div>
                            <span style="color: var(--text-secondary); font-size: 0.72rem; display: block; text-transform: uppercase;">Status Check</span>
                            <strong style="color: var(--accent-success);"><asp:Literal ID="litPreviewStatus" runat="server"></asp:Literal></strong>
                        </div>
                    </asp:Panel>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>

    <!-- 7. Beneficiary Information Guidelines -->
    <div style="margin-top: 2rem; background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem 1.5rem; border-radius: 12px; font-size: 0.92rem; color: var(--text-secondary);">
        <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 0.6rem; display: flex; align-items: center; gap: 6px; font-size: 1.35rem;"><i class="fa-solid fa-circle-info" style="color: var(--accent-primary);"></i> Trusted Recipient Guidelines</h4>
        <ul style="padding-left: 1.25rem; line-height: 1.6;">
            <li><strong>Own account registration</strong> is restricted. You cannot register your own account numbers as destinations.</li>
            <li>Only <strong>active accounts</strong> in good administrative standing can be added as recipients. Closed or frozen accounts will fail verification.</li>
            <li>Duplicate beneficiary listings (registering the same target account number multiple times) are blocked.</li>
            <li>Beneficiaries must be registered and verified here first before they become eligible options on the <strong>Fund Transfer</strong> page.</li>
        </ul>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <style>
        .btn-reveal-hold {
            background: transparent;
            border: 1px solid var(--border-color, rgba(255, 255, 255, 0.15));
            color: var(--text-muted, #94a3b8);
            padding: 2px 8px;
            border-radius: 6px;
            font-size: 0.75rem;
            font-weight: 500;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 5px;
            user-select: none;
            -webkit-user-select: none;
            outline: none;
            transition: all 0.2s ease;
        }
        .btn-reveal-hold:hover {
            color: var(--text-main, #f8fafc);
            border-color: var(--border-hover, rgba(255, 255, 255, 0.3));
        }
    </style>
    <script type="text/javascript">
        function openAddRecipientModal() {
            if (typeof Page_BlockSubmit !== 'undefined') {
                Page_BlockSubmit = false;
            }
            var modal = document.getElementById('pnlAddBeneficiaryModal');
            if (modal) {
                modal.style.display = 'flex';
            }
            if (typeof hideGlobalLoader === 'function') {
                hideGlobalLoader();
            }
            return false;
        }

        function closeAddRecipientModal() {
            var modal = document.getElementById('pnlAddBeneficiaryModal');
            if (modal) {
                modal.style.display = 'none';
            }
            return false;
        }

        // Helper to bind card container clicks to select button triggers
        function selectCard(beneficiaryId) {
            var btn = document.getElementById("btnDetails_" + beneficiaryId);
            if (btn) btn.click();
        }

        // Hold to reveal masking logic
        function setupHoldToReveal() {
            function findRevealButton(el) {
                while (el && el !== document) {
                    if (el.classList && el.classList.contains('btn-reveal-hold')) {
                        return el;
                    }
                    el = el.parentElement;
                }
                return null;
            }

            function getTarget(btn) {
                if (!btn) return null;
                var targetId = btn.getAttribute('data-target');
                if (targetId) {
                    var el = document.getElementById(targetId);
                    if (el) return el;
                }
                var parent = btn.parentElement;
                if (parent) {
                    var sibling = parent.querySelector('.maskable-number');
                    if (sibling) return sibling;
                }
                return null;
            }

            function reveal(btn) {
                var target = getTarget(btn);
                var unmasked = btn.getAttribute('data-unmasked');
                if (target && unmasked) {
                    target.innerText = unmasked;
                }
            }

            function mask(btn) {
                var target = getTarget(btn);
                var masked = btn.getAttribute('data-masked');
                if (target && masked) {
                    target.innerText = masked;
                }
            }

            function maskAll() {
                var btns = document.querySelectorAll('.btn-reveal-hold');
                btns.forEach(function(b) { mask(b); });
            }

            window.addEventListener('mouseup', maskAll);
            window.addEventListener('touchend', maskAll);
            window.addEventListener('touchcancel', maskAll);

            document.addEventListener('mousedown', function(e) {
                var btn = findRevealButton(e.target);
                if (btn) {
                    e.preventDefault();
                    reveal(btn);
                }
            });

            document.addEventListener('mouseup', function(e) {
                var btn = findRevealButton(e.target);
                if (btn) {
                    mask(btn);
                }
            });

            document.addEventListener('mouseleave', function(e) {
                var btn = findRevealButton(e.target);
                if (btn) {
                    mask(btn);
                } else {
                    maskAll();
                }
            }, true);

            document.addEventListener('touchstart', function(e) {
                var btn = findRevealButton(e.target);
                if (btn) {
                    e.preventDefault();
                    reveal(btn);
                }
            }, { passive: false });

            document.addEventListener('keydown', function(e) {
                if (e.key === ' ' || e.key === 'Enter') {
                    var btn = findRevealButton(e.target);
                    if (btn) {
                        e.preventDefault();
                        reveal(btn);
                    }
                }
            });

            document.addEventListener('keyup', function(e) {
                if (e.key === ' ' || e.key === 'Enter') {
                    var btn = findRevealButton(e.target);
                    if (btn) {
                        mask(btn);
                    }
                }
            });

            document.addEventListener('contextmenu', function(e) {
                var btn = findRevealButton(e.target);
                if (btn) {
                    e.preventDefault();
                    mask(btn);
                }
            });
        }

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', setupHoldToReveal);
        } else {
            setupHoldToReveal();
        }

        if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function() {
                var btns = document.querySelectorAll('.btn-reveal-hold');
                btns.forEach(function(b) {
                    var masked = b.getAttribute('data-masked');
                    var targetId = b.getAttribute('data-target');
                    var el = targetId ? document.getElementById(targetId) : (b.parentElement ? b.parentElement.querySelector('.maskable-number') : null);
                    if (el && masked) el.innerText = masked;
                });
            });
        }
    </script>
</asp:Content>
