<%@ Page Title="Sign In" Language="C#" MasterPageFile="~/Layouts/Guest.master" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="banking_frontend.Auth.Login" %>

<asp:Content ID="Content1" ContentPlaceHolderID="GuestHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/Login.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="GuestContent" runat="server">
    <h2 class="auth-title">Welcome Back</h2>
    <p class="auth-subtitle">Access your secure digital banking portal</p>

    <!-- Error Alert Banner -->
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
        <i class="fa-solid fa-circle-exclamation"></i>
        <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Info/Success Alert Banner -->
    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="alert-custom">
        <i class="fa-solid fa-circle-info" id="msgIcon"></i>
        <span><asp:Literal ID="litInfoMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Login Fields -->
    <div class="form-group-custom">
        <div class="input-group-custom">
            <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control-custom" placeholder="Username or Email" autocomplete="username"></asp:TextBox>
            <i class="fa-solid fa-user input-icon"></i>
        </div>
        <asp:RequiredFieldValidator ID="rfvUsername" runat="server" 
            ControlToValidate="txtUsername" 
            ErrorMessage="Username or Email is required." 
            CssClass="error-message" 
            Display="Dynamic"
            EnableClientScript="false"></asp:RequiredFieldValidator>
    </div>

    <div class="form-group-custom">
        <div class="input-group-custom">
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Security Password" autocomplete="current-password"></asp:TextBox>
            <i class="fa-solid fa-lock input-icon"></i>
            <i class="fa-solid fa-eye-slash toggle-eye" id="togglePasswordBtn"></i>
        </div>
        <asp:RequiredFieldValidator ID="rfvPassword" runat="server" 
            ControlToValidate="txtPassword" 
            ErrorMessage="Password is required." 
            CssClass="error-message" 
            Display="Dynamic"
            EnableClientScript="false"></asp:RequiredFieldValidator>
    </div>

    <div class="auth-options">
        <label class="checkbox-custom">
            <asp:CheckBox ID="chkRememberMe" runat="server" /> Remember me
        </label>
        <a href="ForgotPassword.aspx">Forgot password?</a>
    </div>

    <asp:Button ID="btnLogin" runat="server" Text="Sign In Securely" CssClass="btn-auth-submit" OnClick="btnLogin_Click" formnovalidate="formnovalidate" />

    <div class="auth-footer-link">
        <span>Don't have an account?</span>
        <a href="Register.aspx" style="font-weight: 600;">Register Now</a>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="GuestScripts" runat="server">
    <script type="text/javascript">
        // Password Visibility Toggle Script
        document.addEventListener("DOMContentLoaded", function () {
            // Clear any stale sessionStorage timers
            sessionStorage.removeItem('token_remaining_seconds');
            sessionStorage.removeItem('token_timer_set_at');

            var toggleBtn = document.getElementById("togglePasswordBtn");
            var passwordInput = document.getElementById('<%= txtPassword.ClientID %>');

            if (toggleBtn && passwordInput) {
                toggleBtn.addEventListener("click", function () {
                    if (passwordInput.type === "password") {
                        passwordInput.type = "text";
                        toggleBtn.classList.remove("fa-eye-slash");
                        toggleBtn.classList.add("fa-eye");
                    } else {
                        passwordInput.type = "password";
                        toggleBtn.classList.remove("fa-eye");
                        toggleBtn.classList.add("fa-eye-slash");
                    }
                });
            }
        });
    </script>
</asp:Content>
