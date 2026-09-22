<%@ Page Title="Forgot Password" Language="C#" MasterPageFile="~/Layouts/Guest.master" AutoEventWireup="true" CodeBehind="ForgotPassword.aspx.cs" Inherits="banking_frontend.Auth.ForgotPassword" %>

<asp:Content ID="Content1" ContentPlaceHolderID="GuestHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/ForgotPassword.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="GuestContent" runat="server">

    <%-- ======================================================= --%>
    <%-- PANEL 1: Email Entry — Send OTP                         --%>
    <%-- ======================================================= --%>
    <asp:Panel ID="pnlForm" runat="server">
        <h2 class="auth-title">Password Recovery</h2>
        <p class="auth-subtitle">Enter your registered email address and we'll send a one-time verification code.</p>

        <%-- Error Alert --%>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <div class="form-group-custom">
            <div class="input-group-custom">
                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control-custom" placeholder="Enter your registered email" autocomplete="email"></asp:TextBox>
                <i class="fa-solid fa-envelope input-icon"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvEmail" runat="server"
                ControlToValidate="txtEmail"
                ErrorMessage="Email address is required."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgEmail"></asp:RequiredFieldValidator>
            <asp:RegularExpressionValidator ID="revEmail" runat="server"
                ControlToValidate="txtEmail"
                ValidationExpression="^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"
                ErrorMessage="Invalid email format."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgEmail"></asp:RegularExpressionValidator>
        </div>

        <asp:Button ID="btnSendOtp" runat="server" Text="Send Verification Code" CssClass="btn-auth-submit" OnClick="btnSendOtp_Click" formnovalidate="formnovalidate" ValidationGroup="vgEmail" />
    </asp:Panel>

    <%-- ======================================================= --%>
    <%-- PANEL 2: OTP Verification                               --%>
    <%-- ======================================================= --%>
    <asp:Panel ID="pnlVerifyOtp" runat="server" Visible="false">
        <div class="otp-sent-icon">
            <i class="fa-regular fa-envelope-open"></i>
        </div>
        <h2 class="auth-title">Verify Your Code</h2>
        <p class="auth-subtitle">
            A 6-digit verification code has been sent to<br />
            <strong><asp:Literal ID="litMaskedEmail" runat="server"></asp:Literal></strong>
        </p>

        <%-- OTP Error Alert --%>
        <asp:Panel ID="pnlOtpError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litOtpErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <div class="form-group-custom">
            <div class="input-group-custom">
                <asp:TextBox ID="txtOtp" runat="server" CssClass="form-control-custom otp-input" placeholder="Enter 6-digit code" MaxLength="6" autocomplete="one-time-code"></asp:TextBox>
                <i class="fa-solid fa-shield-halved input-icon"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvOtp" runat="server"
                ControlToValidate="txtOtp"
                ErrorMessage="Verification code is required."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgOtp"></asp:RequiredFieldValidator>
            <asp:RegularExpressionValidator ID="revOtp" runat="server"
                ControlToValidate="txtOtp"
                ValidationExpression="^\d{6}$"
                ErrorMessage="Enter a valid 6-digit code."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgOtp"></asp:RegularExpressionValidator>
        </div>

        <asp:Button ID="btnVerifyOtp" runat="server" Text="Verify Code" CssClass="btn-auth-submit" OnClick="btnVerifyOtp_Click" formnovalidate="formnovalidate" ValidationGroup="vgOtp" />

        <div class="otp-resend-row">
            <span>Didn't receive it?</span>
            <asp:LinkButton ID="lnkResendOtp" runat="server" OnClick="btnSendOtp_Click" CssClass="resend-link">Resend Code</asp:LinkButton>
        </div>
    </asp:Panel>

    <%-- ======================================================= --%>
    <%-- PANEL 3: New Password Entry                             --%>
    <%-- ======================================================= --%>
    <asp:Panel ID="pnlResetPassword" runat="server" Visible="false">
        <div class="otp-sent-icon otp-sent-success">
            <i class="fa-solid fa-shield-halved"></i>
        </div>
        <h2 class="auth-title">Set New Password</h2>
        <p class="auth-subtitle">Your identity is verified. Create a strong new password for your account.</p>

        <%-- Reset Error Alert --%>
        <asp:Panel ID="pnlResetError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litResetErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <div class="form-group-custom">
            <div class="input-group-custom">
                <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="New Password (min 8 chars, 1 uppercase, 1 digit)" autocomplete="new-password"></asp:TextBox>
                <i class="fa-solid fa-lock input-icon"></i>
                <i class="fa-solid fa-eye-slash toggle-eye" id="toggleNewPasswordBtn"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server"
                ControlToValidate="txtNewPassword"
                ErrorMessage="New password is required."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgReset"></asp:RequiredFieldValidator>
            <asp:RegularExpressionValidator ID="revNewPassword" runat="server"
                ControlToValidate="txtNewPassword"
                ValidationExpression="^(?=.*[A-Z])(?=.*\d).{8,}$"
                ErrorMessage="Password must be at least 8 characters with 1 uppercase and 1 digit."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgReset"></asp:RegularExpressionValidator>
        </div>

        <div class="form-group-custom">
            <div class="input-group-custom">
                <asp:TextBox ID="txtConfirmNewPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Confirm New Password" autocomplete="new-password"></asp:TextBox>
                <i class="fa-solid fa-key input-icon"></i>
                <i class="fa-solid fa-eye-slash toggle-eye" id="toggleConfirmNewPasswordBtn"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvConfirmNewPassword" runat="server"
                ControlToValidate="txtConfirmNewPassword"
                ErrorMessage="Please confirm your new password."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgReset"></asp:RequiredFieldValidator>
            <asp:CompareValidator ID="cvConfirmNewPassword" runat="server"
                ControlToValidate="txtConfirmNewPassword"
                ControlToCompare="txtNewPassword"
                Operator="Equal"
                Type="String"
                ErrorMessage="Passwords do not match."
                CssClass="error-message"
                Display="Dynamic"
                EnableClientScript="false"
                ValidationGroup="vgReset"></asp:CompareValidator>
        </div>

        <asp:Button ID="btnUpdatePassword" runat="server" Text="Update Password" CssClass="btn-auth-submit" OnClick="btnUpdatePassword_Click" formnovalidate="formnovalidate" ValidationGroup="vgReset" />
    </asp:Panel>

    <div class="auth-footer-link">
        <a href="Login.aspx" style="font-weight: 600;"><i class="fa-solid fa-arrow-left" style="margin-right: 6px;"></i> Back to Sign In</a>
    </div>

</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="GuestScripts" runat="server">
    <script type="text/javascript">
        document.addEventListener("DOMContentLoaded", function () {
            // Password visibility toggles for Panel 3
            setupToggle("toggleNewPasswordBtn", '<%= txtNewPassword.ClientID %>');
            setupToggle("toggleConfirmNewPasswordBtn", '<%= txtConfirmNewPassword.ClientID %>');

            // OTP input: digits only, auto-submit hint
            var otpInput = document.getElementById('<%= txtOtp.ClientID %>');
            if (otpInput) {
                otpInput.addEventListener('input', function () {
                    this.value = this.value.replace(/[^0-9]/g, '').slice(0, 6);
                });
            }

            function setupToggle(btnId, inputId) {
                var btn = document.getElementById(btnId);
                var input = document.getElementById(inputId);
                if (btn && input) {
                    btn.addEventListener("click", function () {
                        if (input.type === "password") {
                            input.type = "text";
                            btn.classList.remove("fa-eye-slash");
                            btn.classList.add("fa-eye");
                        } else {
                            input.type = "password";
                            btn.classList.remove("fa-eye");
                            btn.classList.add("fa-eye-slash");
                        }
                    });
                }
            }
        });
    </script>
</asp:Content>
