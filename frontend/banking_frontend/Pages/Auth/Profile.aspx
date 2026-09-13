<%@ Page Title="Profile & Settings" Language="C#" MasterPageFile="~/Layouts/Customer.master" AutoEventWireup="true" CodeBehind="Profile.aspx.cs" Inherits="banking_frontend.Auth.CustomerProfile" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="CustomerHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/Profile.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="CustomerContent" runat="server">
    <!-- Feedback Alerts -->
    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.5rem;">
        <i class="fa-solid fa-circle-check"></i>
        <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
    </asp:Panel>
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.5rem;">
        <i class="fa-solid fa-circle-exclamation"></i>
        <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Main Profile Display UpdatePanel -->
    <asp:UpdatePanel ID="updProfileDisplay" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <!-- 1. Profile Overview Summary Card -->
            <div class="profile-overview-card">
                <div class="metric-glow" style="top:-40px; left:-40px; width:150px; height:150px; background: radial-gradient(circle, rgba(37,99,235,0.15) 0%, transparent 70%); pointer-events: none;"></div>
                <div style="display: flex; align-items: center; gap: 1.5rem; flex-wrap: wrap;">
                    <div class="profile-avatar-large">
                        <asp:Literal ID="litOverAvatar" runat="server">JD</asp:Literal>
                    </div>
                    <div>
                        <h1 style="font-size: 1.6rem; font-weight: 700; color: var(--text-primary); margin-bottom: 4px;"><asp:Literal ID="litOverName" runat="server">John Doe</asp:Literal></h1>
                        <p style="color: var(--text-secondary); font-size: 0.88rem; margin-bottom: 8px;">Member since: <asp:Literal ID="litOverSince" runat="server">Jan 2026</asp:Literal></p>
                        <div style="display: flex; gap: 6px; flex-wrap: wrap;">
                            <span class="account-type-badge badge-fd" style="font-size: 0.65rem; padding: 2px 8px;"><asp:Literal ID="litOverType" runat="server">Individual</asp:Literal></span>
                            <span class="account-type-badge badge-fd" style="font-size: 0.65rem; padding: 2px 8px; background: rgba(16, 185, 129, 0.08); border-color: rgba(16,185,129,0.15); color: var(--accent-success);"><i class="fa-solid fa-circle-check" style="margin-right: 4px;"></i>KYC: <asp:Literal ID="litOverKYC" runat="server">Verified</asp:Literal></span>
                        </div>
                    </div>
                </div>
                <div style="display: flex; gap: 0.5rem;">
                    <button type="button" class="btn-action-primary-custom" onclick="openProfileModal('pnlProfileModal');">
                        <i class="fa-solid fa-pen-to-square"></i> Edit Profile Data
                    </button>
                </div>
            </div>

            <!-- Main Workspace Grid -->
            <div class="profile-workspace-grid">
                <!-- LEFT COLUMN: Info Profiles -->
                <div>
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-address-card" style="color: var(--accent-primary);"></i> Personal Profile Details</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        <div class="profile-row">
                            <span class="profile-label">Full Customer Name</span>
                            <span class="profile-value"><asp:Literal ID="litPersName" runat="server">John Doe</asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Date of Birth</span>
                            <span class="profile-value"><asp:Literal ID="litPersDOB" runat="server">01 Jan 1990</asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Gender Classification</span>
                            <span class="profile-value"><asp:Literal ID="litPersGender" runat="server">Not Specified</asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Customer Reference ID</span>
                            <span class="profile-value"><asp:Literal ID="litPersId" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">PAN Card Number</span>
                            <span class="profile-value"><asp:Literal ID="litPersPAN" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Driving License Number</span>
                            <span class="profile-value"><asp:Literal ID="litPersDrivingLicense" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Nationality</span>
                            <span class="profile-value"><asp:Literal ID="litPersNationality" runat="server">India</asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Registered Occupation</span>
                            <span class="profile-value"><asp:Literal ID="litPersOccupation" runat="server">Professional</asp:Literal></span>
                        </div>
                    </div>

                    <!-- 3. KYC Verification Details -->
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-shield-halved" style="color: var(--accent-primary);"></i> KYC Verification Status</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        
                        <asp:Panel ID="pnlPendingKycAlert" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger" style="margin-bottom: 1.25rem;">
                            <i class="fa-solid fa-triangle-exclamation"></i>
                            <div>
                                <strong style="display:block; font-size:0.85rem;">KYC Status Pending</strong>
                                <span style="font-size:0.75rem;">Your identity audit check is pending review. Actions are locked.</span>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlVerifiedKycDetails" runat="server">
                            <div class="profile-row">
                                <span class="profile-label">Verification Status</span>
                                <span class="profile-value" style="color: var(--accent-success);"><i class="fa-solid fa-circle-check"></i> <asp:Literal ID="litKycStatus" runat="server">Verified</asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Audit Approval Date</span>
                                <span class="profile-value"><asp:Literal ID="litKycDate" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Verification Method</span>
                                <span class="profile-value"><asp:Literal ID="litKycMethod" runat="server">Electronic ID check</asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Category Tier</span>
                                <span class="profile-value"><asp:Literal ID="litKycCategory" runat="server">Individual</asp:Literal></span>
                            </div>
                        </asp:Panel>
                    </div>

                    <!-- 7. Security Settings -->
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-key" style="color: var(--accent-primary);"></i> Login Security Credentials</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        
                        <asp:UpdatePanel ID="updPasswordSection" runat="server" UpdateMode="Conditional">
                            <ContentTemplate>
                                <asp:Panel ID="pnlPassSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="margin-bottom: 1.25rem;">
                                    <i class="fa-solid fa-circle-check"></i>
                                    <span><asp:Literal ID="litPassSuccess" runat="server">Security login password successfully updated!</asp:Literal></span>
                                </asp:Panel>

                                <div class="form-group-custom" style="margin-bottom: 0.75rem;">
                                    <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Current Login Password</label>
                                    <div class="input-group-custom">
                                        <i class="fa-solid fa-lock input-icon"></i>
                                        <asp:TextBox ID="txtOldPassword" runat="server" TextMode="Password" class="form-control-custom" placeholder="xxxxxxxx"></asp:TextBox>
                                    </div>
                                    <asp:RequiredFieldValidator ID="rfvOldPassword" runat="server" 
                                        ControlToValidate="txtOldPassword" 
                                        ValidationGroup="PasswordGroup"
                                        ErrorMessage="Current password is required." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:RequiredFieldValidator>
                                    <asp:CustomValidator ID="cvOldPassword" runat="server" 
                                        ValidationGroup="PasswordGroup"
                                        ErrorMessage="Current password did not match." 
                                        CssClass="error-message" 
                                        Display="Dynamic" 
                                        EnableClientScript="false"></asp:CustomValidator>
                                </div>
                                <div style="display: grid; grid-template-columns: 1fr 1fr; gap:0.75rem; margin-bottom:1.25rem;">
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">New Password</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-key input-icon"></i>
                                            <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" class="form-control-custom" placeholder="xxxxxxxx"></asp:TextBox>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" 
                                            ControlToValidate="txtNewPassword" 
                                            ValidationGroup="PasswordGroup"
                                            ErrorMessage="New password is required." 
                                            CssClass="error-message" 
                                            Display="Dynamic" 
                                            EnableClientScript="false"></asp:RequiredFieldValidator>
                                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server"
                                            ControlToValidate="txtNewPassword"
                                            ValidationGroup="PasswordGroup"
                                            ValidationExpression="^(?=.*[A-Z])(?=.*\d).{8,}$"
                                            ErrorMessage="Password must be at least 8 characters with 1 uppercase letter and 1 digit."
                                            CssClass="error-message"
                                            Display="Dynamic"
                                            EnableClientScript="false"></asp:RegularExpressionValidator>
                                    </div>
                                    <div class="form-group-custom" style="margin-bottom: 0;">
                                        <label style="font-size: 0.75rem; color: var(--text-secondary); display: block; margin-bottom: 0.4rem;">Confirm Password</label>
                                        <div class="input-group-custom">
                                            <i class="fa-solid fa-key input-icon"></i>
                                            <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" class="form-control-custom" placeholder="xxxxxxxx"></asp:TextBox>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" 
                                            ControlToValidate="txtConfirmPassword" 
                                            ValidationGroup="PasswordGroup"
                                            ErrorMessage="Confirm password is required." 
                                            CssClass="error-message" 
                                            Display="Dynamic" 
                                            EnableClientScript="false"></asp:RequiredFieldValidator>
                                        <asp:CompareValidator ID="cvConfirmPassword" runat="server"
                                            ControlToValidate="txtConfirmPassword"
                                            ControlToCompare="txtNewPassword"
                                            ValidationGroup="PasswordGroup"
                                            Operator="Equal"
                                            Type="String"
                                            ErrorMessage="Passwords do not match."
                                            CssClass="error-message"
                                            Display="Dynamic"
                                            EnableClientScript="false"></asp:CompareValidator>
                                    </div>
                                </div>
                                <asp:Button ID="btnUpdatePassword" runat="server" Text="Update Security Password" CssClass="btn-auth-submit" style="padding:10px;" OnClick="btnUpdatePassword_Click" ValidationGroup="PasswordGroup" data-no-loader="true" />
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </div>
                </div>

                <!-- RIGHT COLUMN: Sub-list workspaces & Security settings -->
                <div>
                    <!-- 5. Residential Address Details -->
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-map-location-dot" style="color: var(--accent-primary);"></i> Residential Address Details</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        
                        <!-- Read-Only View Panel -->
                        <asp:Panel ID="pnlAddressView" runat="server">
                            <div class="profile-row">
                                <span class="profile-label">Address Line 1</span>
                                <span class="profile-value"><asp:Literal ID="litAddrLine1" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Address Line 2</span>
                                <span class="profile-value"><asp:Literal ID="litAddrLine2" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">City</span>
                                <span class="profile-value"><asp:Literal ID="litAddrCity" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">State</span>
                                <span class="profile-value"><asp:Literal ID="litAddrState" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Zip / Postal Code</span>
                                <span class="profile-value"><asp:Literal ID="litAddrPostal" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Country</span>
                                <span class="profile-value"><asp:Literal ID="litAddrCountry" runat="server">India</asp:Literal></span>
                            </div>
                            <div class="profile-row">
                                <span class="profile-label">Address Classification</span>
                                <span class="profile-value"><asp:Literal ID="litAddrType" runat="server">Permanent</asp:Literal></span>
                            </div>
                            <div style="margin-top: 1.5rem; text-align: right;">
                                <button type="button" class="btn-action-primary-custom" onclick="openProfileModal('pnlAddressModal');">
                                    <i class="fa-solid fa-pen-to-square"></i> Edit Address Details
                                </button>
                            </div>
                        </asp:Panel>
                    </div>


                    <!-- 4. Contact Information -->
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-envelope-open-text" style="color: var(--accent-primary);"></i> Contact Credentials</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        <div class="profile-row">
                            <span class="profile-label">Primary Registered Email</span>
                            <span class="profile-value"><asp:Literal ID="litContEmail" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Primary Registered Phone</span>
                            <span class="profile-value"><asp:Literal ID="litContPhone" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Alternate Contact Line</span>
                            <span class="profile-value"><asp:Literal ID="litContAltPhone" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div class="profile-row">
                            <span class="profile-label">Recovery Backup Email</span>
                            <span class="profile-value"><asp:Literal ID="litContRecovery" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></span>
                        </div>
                        <div style="margin-top: 1rem; text-align: right;">
                            <button type="button" class="btn-action-primary-custom" onclick="openProfileModal('pnlContactModal');">
                                <i class="fa-solid fa-pen-to-square"></i> Change Phone or Email
                            </button>
                        </div>
                    </div>

                    <!-- 8. Portal Preferences -->
                    <div class="profile-box-section">
                        <h3 class="profile-box-title"><i class="fa-solid fa-palette" style="color: var(--accent-primary);"></i> Portal Preferences</h3>
                        <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                        <p style="color: var(--text-secondary); font-size: 0.85rem; margin-bottom: 1rem;">Choose your preferred display theme for the portal interface.</p>
                        <div style="display: flex; gap: 1rem; margin-top: 1rem;">
                            <button type="button" onclick="setPortalTheme('dark')" class="theme-select-btn dark-theme-btn">
                                <i class="fa-solid fa-moon"></i> Dark Theme
                            </button>
                            <button type="button" onclick="setPortalTheme('light')" class="theme-select-btn light-theme-btn">
                                <i class="fa-solid fa-sun"></i> Light Theme
                            </button>
                        </div>
                    </div>
                </div>
            </div>

            <!-- 9. Activity Information (Footer Ledger Card) -->
            <div style="margin-top: 1rem; background: var(--glass-bg); border: 1px solid var(--glass-border); padding: 1.5rem; border-radius: 16px; font-size: 0.8rem; color: var(--text-secondary); box-shadow:var(--shadow-sm);">
                <h4 style="color: var(--text-primary); font-weight: 600; margin-bottom: 1rem; display: flex; align-items: center; gap: 8px;"><i class="fa-solid fa-circle-info" style="color: var(--accent-primary);"></i> Audit Activity Footprint Log</h4>
                <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 1.5rem; text-align: center;">
                    <div>
                        <span style="color: var(--text-muted); font-size: 0.72rem; display: block; text-transform: uppercase;">Profile Created</span>
                        <strong style="color:var(--text-primary);"><asp:Literal ID="litActSince" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></strong>
                    </div>
                    <div>
                        <span style="color: var(--text-muted); font-size: 0.72rem; display: block; text-transform: uppercase;">Last Sign-in</span>
                        <strong style="color:var(--text-primary);"><asp:Literal ID="litActLastLogin" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></strong>
                    </div>
                    <div>
                        <span style="color: var(--text-muted); font-size: 0.72rem; display: block; text-transform: uppercase;">Last Credentials Change</span>
                        <strong style="color:var(--text-primary);"><asp:Literal ID="litActLastPassChange" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></strong>
                    </div>
                    <div>
                        <span style="color: var(--text-muted); font-size: 0.72rem; display: block; text-transform: uppercase;">Last Profile Update</span>
                        <strong style="color:var(--text-primary);"><asp:Literal ID="litActLastUpdate" runat="server"><span style="color: var(--text-muted); font-style: italic;">Not Provided</span></asp:Literal></strong>
                    </div>
                    <div>
                        <span style="color: var(--text-muted); font-size: 0.72rem; display: block; text-transform: uppercase;">Recent Failed Logins</span>
                        <strong style="color:var(--accent-success);"><asp:Literal ID="litActRecentFailed" runat="server">0 Attempts</asp:Literal></strong>
                    </div>
                </div>
            </div>
        </ContentTemplate>
    </asp:UpdatePanel>

    <!-- Address Editing Modal Dialogue Box -->
    <asp:Panel ID="pnlAddressModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 500px; box-shadow: var(--shadow-lg); position: relative;">
            <asp:UpdatePanel ID="updAddressModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <!-- Close Button -->
                    <button type="button" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeProfileModal('pnlAddressModal');">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-map-location-dot" style="color: var(--accent-primary);"></i>
                        <span>Update Residential Address</span>
                    </h3>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0 1.25rem; border-radius: 2px;" />

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Address Line 1</label>
                            <asp:TextBox ID="txtAddrLine1" runat="server" CssClass="form-control-custom" placeholder="e.g. 100 Main St, Apt 4B"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvAddrLine1" runat="server" 
                                ControlToValidate="txtAddrLine1" 
                                ValidationGroup="AddressGroup"
                                ErrorMessage="Address Line 1 is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                        </div>
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Address Line 2 (Optional)</label>
                            <asp:TextBox ID="txtAddrLine2" runat="server" CssClass="form-control-custom" placeholder="e.g. Building B"></asp:TextBox>
                        </div>
                        <div style="display:grid; grid-template-columns:1fr 1fr; gap:1rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">City</label>
                                <asp:TextBox ID="txtAddrCity" runat="server" CssClass="form-control-custom" placeholder="e.g. New York"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvAddrCity" runat="server" 
                                    ControlToValidate="txtAddrCity" 
                                    ValidationGroup="AddressGroup"
                                    ErrorMessage="City is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">State</label>
                                <asp:TextBox ID="txtAddrState" runat="server" CssClass="form-control-custom" placeholder="e.g. NY"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvAddrState" runat="server" 
                                    ControlToValidate="txtAddrState" 
                                    ValidationGroup="AddressGroup"
                                    ErrorMessage="State is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                            </div>
                        </div>
                        <div style="display:grid; grid-template-columns:1fr 1fr; gap:1rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Zip / Postal Code</label>
                                <asp:TextBox ID="txtAddrPostal" runat="server" CssClass="form-control-custom" placeholder="e.g. 10001"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvAddrPostal" runat="server" 
                                    ControlToValidate="txtAddrPostal" 
                                    ValidationGroup="AddressGroup"
                                    ErrorMessage="Postal Code is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RegularExpressionValidator ID="revAddrPostal" runat="server" 
                                    ControlToValidate="txtAddrPostal" 
                                    ValidationGroup="AddressGroup"
                                    ValidationExpression="^[a-zA-Z0-9\s\-]{3,10}$" 
                                    ErrorMessage="Invalid postal code format." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Address Classification</label>
                                <uc:DropDown ID="ddlAddrType" runat="server" />
                            </div>
                        </div>
                        <asp:CustomValidator ID="cvAddrError" runat="server"
                            ValidationGroup="AddressGroup"
                            CssClass="error-message"
                            Display="Dynamic"
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <button type="button" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" onclick="closeProfileModal('pnlAddressModal');">Cancel</button>
                        <asp:Button ID="btnSaveAddress" runat="server" Text="Save Changes" CssClass="btn-auth-submit" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0;" OnClick="btnSaveAddress_Click" ValidationGroup="AddressGroup" data-no-loader="true" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>

    <!-- Personal Profile Data Editing Modal Dialogue Box -->
    <asp:Panel ID="pnlProfileModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 500px; box-shadow: var(--shadow-lg); position: relative;">
            <asp:UpdatePanel ID="updProfileModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <button type="button" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeProfileModal('pnlProfileModal');">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-user-pen" style="color: var(--accent-primary);"></i>
                        <span>Update Personal Profile Data</span>
                    </h3>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0 1.25rem; border-radius: 2px;" />

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <div style="display:grid; grid-template-columns:1fr 1fr; gap:1rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">First Name</label>
                                <asp:TextBox ID="txtProfFirstName" runat="server" CssClass="form-control-custom" placeholder="First Name"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvProfFirstName" runat="server" 
                                    ControlToValidate="txtProfFirstName" 
                                    ValidationGroup="ProfileGroup"
                                    ErrorMessage="First name is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RegularExpressionValidator ID="revProfFirstName" runat="server"
                                    ControlToValidate="txtProfFirstName"
                                    ValidationGroup="ProfileGroup"
                                    ValidationExpression="^[a-zA-Z\s\.\-']{2,50}$"
                                    ErrorMessage="Please enter a valid first name (letters only)."
                                    CssClass="error-message"
                                    Display="Dynamic"
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Last Name</label>
                                <asp:TextBox ID="txtProfLastName" runat="server" CssClass="form-control-custom" placeholder="Last Name"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvProfLastName" runat="server" 
                                    ControlToValidate="txtProfLastName" 
                                    ValidationGroup="ProfileGroup"
                                    ErrorMessage="Last name is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:RegularExpressionValidator ID="revProfLastName" runat="server"
                                    ControlToValidate="txtProfLastName"
                                    ValidationGroup="ProfileGroup"
                                    ValidationExpression="^[a-zA-Z\s\.\-']{1,50}$"
                                    ErrorMessage="Please enter a valid last name (letters only)."
                                    CssClass="error-message"
                                    Display="Dynamic"
                                    EnableClientScript="false"></asp:RegularExpressionValidator>
                            </div>
                        </div>
                        <div style="display:grid; grid-template-columns:1fr 1fr; gap:1rem;">
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Gender</label>
                                <asp:DropDownList ID="ddlProfGender" runat="server" CssClass="form-control-custom" style="background:var(--bg-primary); color:var(--text-primary);">
                                    <asp:ListItem Text="Male" Value="Male"></asp:ListItem>
                                    <asp:ListItem Text="Female" Value="Female"></asp:ListItem>
                                    <asp:ListItem Text="Other" Value="Other"></asp:ListItem>
                                    <asp:ListItem Text="Not Specified" Value="Not Specified"></asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="form-group-custom" style="margin-bottom:0;">
                                <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Date of Birth</label>
                                <asp:TextBox ID="txtProfDOB" runat="server" TextMode="Date" CssClass="form-control-custom"></asp:TextBox>
                                <asp:RequiredFieldValidator ID="rfvProfDOB" runat="server" 
                                    ControlToValidate="txtProfDOB" 
                                    ValidationGroup="ProfileGroup"
                                    ErrorMessage="Date of birth is required." 
                                    CssClass="error-message" 
                                    Display="Dynamic" 
                                    EnableClientScript="false"></asp:RequiredFieldValidator>
                                <asp:CustomValidator ID="cvProfDOB" runat="server"
                                    ControlToValidate="txtProfDOB"
                                    ValidationGroup="ProfileGroup"
                                    ErrorMessage="Please provide a valid date of birth."
                                    CssClass="error-message"
                                    Display="Dynamic"
                                    EnableClientScript="false"></asp:CustomValidator>
                            </div>
                        </div>
                        <asp:CustomValidator ID="cvProfError" runat="server"
                            ValidationGroup="ProfileGroup"
                            CssClass="error-message"
                            Display="Dynamic"
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <button type="button" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" onclick="closeProfileModal('pnlProfileModal');">Cancel</button>
                        <asp:Button ID="btnSaveProfile" runat="server" Text="Save Changes" CssClass="btn-auth-submit" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: #2563eb;" OnClick="btnSaveProfile_Click" ValidationGroup="ProfileGroup" data-no-loader="true" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>

    <!-- Contact Credentials Editing Modal Dialogue Box -->
    <asp:Panel ID="pnlContactModal" runat="server" ClientIDMode="Static" style="display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.6); backdrop-filter: blur(4px); z-index: 10000; align-items: center; justify-content: center;">
        <div style="background: var(--bg-secondary); border: 1px solid var(--glass-border); border-radius: 16px; padding: 2rem; width: 100%; max-width: 500px; box-shadow: var(--shadow-lg); position: relative;">
            <asp:UpdatePanel ID="updContactModal" runat="server" UpdateMode="Conditional">
                <ContentTemplate>
                    <button type="button" style="position: absolute; top: 1.25rem; right: 1.25rem; color: var(--text-secondary); font-size: 1.2rem; background: none; border: none; cursor: pointer;" onclick="closeProfileModal('pnlContactModal');">
                        <i class="fa-solid fa-xmark"></i>
                    </button>

                    <h3 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem; display: flex; align-items: center; gap: 8px;">
                        <i class="fa-solid fa-envelope-open-text" style="color: var(--accent-primary);"></i>
                        <span>Update Contact Credentials</span>
                    </h3>
                    <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.5rem 0 1.25rem; border-radius: 2px;" />

                    <div style="display:flex; flex-direction:column; gap:1.25rem; margin-bottom:1.5rem;">
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Primary Email Address</label>
                            <asp:TextBox ID="txtContEmailInput" runat="server" CssClass="form-control-custom" placeholder="name@example.com" autocomplete="off"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvContEmail" runat="server" 
                                ControlToValidate="txtContEmailInput" 
                                ValidationGroup="ContactGroup"
                                ErrorMessage="Primary email address is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                            <asp:RegularExpressionValidator ID="revContEmail" runat="server"
                                ControlToValidate="txtContEmailInput"
                                ValidationGroup="ContactGroup"
                                ValidationExpression="^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"
                                ErrorMessage="Invalid email address format (e.g. name@example.com)."
                                CssClass="error-message"
                                Display="Dynamic"
                                EnableClientScript="false"></asp:RegularExpressionValidator>
                        </div>
                        <div class="form-group-custom" style="margin-bottom:0;">
                            <label style="font-size:0.75rem; color:var(--text-secondary); display:block; margin-bottom:0.4rem; font-weight:500;">Primary Phone Number</label>
                            <asp:TextBox ID="txtContPhoneInput" runat="server" CssClass="form-control-custom" placeholder="e.g. 9876543210" autocomplete="off"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvContPhone" runat="server" 
                                ControlToValidate="txtContPhoneInput" 
                                ValidationGroup="ContactGroup"
                                ErrorMessage="Primary phone number is required." 
                                CssClass="error-message" 
                                Display="Dynamic" 
                                EnableClientScript="false"></asp:RequiredFieldValidator>
                            <asp:RegularExpressionValidator ID="revContPhone" runat="server"
                                ControlToValidate="txtContPhoneInput"
                                ValidationGroup="ContactGroup"
                                ValidationExpression="^[0-9]{10}$"
                                ErrorMessage="Phone number must be exactly 10 digits."
                                CssClass="error-message"
                                Display="Dynamic"
                                EnableClientScript="false"></asp:RegularExpressionValidator>
                        </div>
                        <asp:CustomValidator ID="cvContError" runat="server"
                            ValidationGroup="ContactGroup"
                            CssClass="error-message"
                            Display="Dynamic"
                            EnableClientScript="false"></asp:CustomValidator>
                    </div>

                    <div style="display:flex; justify-content:flex-end; gap:0.75rem; align-items: center; margin-top: 1rem;">
                        <button type="button" class="action-btn-dashboard" style="background: rgba(255,255,255,0.05); color: var(--text-primary); border: 1px solid var(--glass-border); padding: 10px 20px; font-size: 0.85rem; font-weight: 600; border-radius: 8px; margin: 0; width: auto; cursor: pointer;" onclick="closeProfileModal('pnlContactModal');">Cancel</button>
                        <asp:Button ID="btnSaveContact" runat="server" Text="Save Changes" CssClass="btn-auth-submit" style="padding: 10px 24px; font-size: 0.85rem; width: auto; margin: 0; background: #2563eb;" OnClick="btnSaveContact_Click" ValidationGroup="ContactGroup" data-no-loader="true" />
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </asp:Panel>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="CustomerScripts" runat="server">
    <script type="text/javascript">
        function validatePasswordChange() {
            var oldPassInput = document.getElementById('<%= txtOldPassword.ClientID %>');
            var newPassInput = document.getElementById('<%= txtNewPassword.ClientID %>');
            var confirmPassInput = document.getElementById('<%= txtConfirmPassword.ClientID %>');

            var errOld = document.getElementById('clientErrOldPass');
            var errNew = document.getElementById('clientErrNewPass');
            var errConfirm = document.getElementById('clientErrConfirmPass');

            var oldVal = oldPassInput ? oldPassInput.value : '';
            var newVal = newPassInput ? newPassInput.value : '';
            var confirmVal = confirmPassInput ? confirmPassInput.value : '';

            var isValid = true;

            // Reset error messages
            if (errOld) { errOld.style.display = 'none'; errOld.innerText = ''; }
            if (errNew) { errNew.style.display = 'none'; errNew.innerText = ''; }
            if (errConfirm) { errConfirm.style.display = 'none'; errConfirm.innerText = ''; }

            // Validate Current Password
            if (!oldVal || oldVal.trim() === '') {
                if (errOld) { errOld.innerText = 'Current password is required.'; errOld.style.display = 'block'; }
                isValid = false;
            }

            // Validate New Password
            if (!newVal || newVal.trim() === '') {
                if (errNew) { errNew.innerText = 'New password is required.'; errNew.style.display = 'block'; }
                isValid = false;
            } else if (newVal.length < 8 || !/[A-Z]/.test(newVal) || !/[0-9]/.test(newVal)) {
                if (errNew) { errNew.innerText = 'Password must be at least 8 characters with 1 uppercase letter and 1 digit.'; errNew.style.display = 'block'; }
                isValid = false;
            }

            // Validate Confirm Password
            if (!confirmVal || confirmVal.trim() === '') {
                if (errConfirm) { errConfirm.innerText = 'Confirm password is required.'; errConfirm.style.display = 'block'; }
                isValid = false;
            } else if (newVal && newVal !== confirmVal) {
                if (errConfirm) { errConfirm.innerText = 'Passwords do not match.'; errConfirm.style.display = 'block'; }
                isValid = false;
            }

            return isValid;
        }

        function openProfileModal(modalId) {
            if (typeof Page_BlockSubmit !== 'undefined') {
                Page_BlockSubmit = false;
            }
            var modal = document.getElementById(modalId);
            if (modal) {
                modal.style.display = 'flex';
            }
            return false;
        }

        function closeProfileModal(modalId) {
            var modal = document.getElementById(modalId);
            if (modal) {
                modal.style.display = 'none';
            }
            return false;
        }

        function setPortalTheme(theme) {
            localStorage.setItem("theme", theme);
            document.documentElement.setAttribute("data-theme", theme);

            // Toggle active classes
            document.querySelectorAll(".theme-select-btn").forEach(function (btn) {
                btn.classList.remove("active");
            });
            if (theme === 'dark') {
                var darkBtn = document.querySelector(".dark-theme-btn");
                if (darkBtn) darkBtn.classList.add("active");
            } else {
                var lightBtn = document.querySelector(".light-theme-btn");
                if (lightBtn) lightBtn.classList.add("active");
            }
        }

        // Match active theme state on render
        document.addEventListener("DOMContentLoaded", function () {
            var theme = localStorage.getItem("theme") || "dark";
            if (theme === 'dark') {
                var darkBtn = document.querySelector(".dark-theme-btn");
                if (darkBtn) darkBtn.classList.add("active");
            } else {
                var lightBtn = document.querySelector(".light-theme-btn");
                if (lightBtn) lightBtn.classList.add("active");
            }
        });

        // Hold-To-Reveal Client Handler (Zero page reload, zero postback, zero loader)
        function setupHoldToReveal() {
            function findRevealButton(target) {
                if (!target) return null;
                if (target.nodeType === 3) target = target.parentElement;
                if (target && typeof target.closest === 'function') {
                    return target.closest('.btn-reveal-hold');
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
        }
        .btn-reveal-hold:hover {
            color: var(--text-main, #f8fafc);
            border-color: var(--border-hover, rgba(255, 255, 255, 0.3));
        }
    </style>
</asp:Content>
