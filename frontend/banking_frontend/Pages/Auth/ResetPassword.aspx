<%@ Page Title="Reset Password" Language="C#" MasterPageFile="~/Layouts/Guest.master" AutoEventWireup="true" CodeBehind="ResetPassword.aspx.cs" Inherits="banking_frontend.Auth.ResetPassword" %>

<asp:Content ID="Content1" ContentPlaceHolderID="GuestHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/ResetPassword.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="GuestContent" runat="server">
    <h2 class="auth-title">Update Password</h2>
    <p class="auth-subtitle">Verify your single-use token and update your security code credentials.</p>

    <!-- Error Alert Banner -->
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
        <i class="fa-solid fa-circle-exclamation"></i>
        <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Reset Password Fields -->
    <div class="form-group-custom">
        <div class="input-group-custom">
            <asp:TextBox ID="txtToken" runat="server" CssClass="form-control-custom" placeholder="Verification Token" autocomplete="off"></asp:TextBox>
            <i class="fa-solid fa-ticket input-icon"></i>
        </div>
        <asp:RequiredFieldValidator ID="rfvToken" runat="server" 
            ControlToValidate="txtToken" 
            ErrorMessage="Verification token is required." 
            CssClass="error-message" 
            Display="Dynamic" 
            EnableClientScript="false"></asp:RequiredFieldValidator>
    </div>

    <div class="form-group-custom">
        <div class="input-group-custom">
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="New Security Password" autocomplete="off"></asp:TextBox>
            <i class="fa-solid fa-lock input-icon"></i>
            <i class="fa-solid fa-eye-slash toggle-eye" id="togglePasswordBtn"></i>
        </div>
        <asp:RequiredFieldValidator ID="rfvPassword" runat="server" 
            ControlToValidate="txtPassword" 
            ErrorMessage="New password is required." 
            CssClass="error-message" 
            Display="Dynamic" 
            EnableClientScript="false"></asp:RequiredFieldValidator>
        <asp:RegularExpressionValidator ID="revPassword" runat="server"
            ControlToValidate="txtPassword"
            ValidationExpression="^(?=.*[A-Z])(?=.*\d).{8,}$"
            ErrorMessage="Password must be at least 8 characters with 1 uppercase letter and 1 digit."
            CssClass="error-message"
            Display="Dynamic"
            EnableClientScript="false"></asp:RegularExpressionValidator>
    </div>

    <div class="form-group-custom">
        <div class="input-group-custom">
            <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Confirm New Password" autocomplete="off"></asp:TextBox>
            <i class="fa-solid fa-key input-icon"></i>
            <i class="fa-solid fa-eye-slash toggle-eye" id="toggleConfirmPasswordBtn"></i>
        </div>
        <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" 
            ControlToValidate="txtConfirmPassword" 
            ErrorMessage="Confirm password is required." 
            CssClass="error-message" 
            Display="Dynamic" 
            EnableClientScript="false"></asp:RequiredFieldValidator>
        <asp:CompareValidator ID="cvConfirmPassword" runat="server"
            ControlToValidate="txtConfirmPassword"
            ControlToCompare="txtPassword"
            Operator="Equal"
            Type="String"
            ErrorMessage="Passwords do not match."
            CssClass="error-message"
            Display="Dynamic"
            EnableClientScript="false"></asp:CompareValidator>
    </div>

    <asp:Button ID="btnReset" runat="server" Text="Update Password" CssClass="btn-auth-submit" OnClick="btnReset_Click" formnovalidate="formnovalidate" />

    <div class="auth-footer-link">
        <a href="Login.aspx" style="font-weight: 600;"><i class="fa-solid fa-arrow-left" style="margin-right: 6px;"></i> Back to Sign In</a>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="GuestScripts" runat="server">
    <script type="text/javascript">
        document.addEventListener("DOMContentLoaded", function () {
            // Password Visibility Toggle Scripts
            setupToggle("togglePasswordBtn", '<%= txtPassword.ClientID %>');
            setupToggle("toggleConfirmPasswordBtn", '<%= txtConfirmPassword.ClientID %>');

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
