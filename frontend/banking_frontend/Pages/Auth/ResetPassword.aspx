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
    <div class="input-group-custom">
        <asp:TextBox ID="txtToken" runat="server" CssClass="form-control-custom" placeholder="Verification Token" Required="true" autocomplete="off"></asp:TextBox>
        <i class="fa-solid fa-ticket input-icon"></i>
    </div>

    <div class="input-group-custom">
        <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="New Security Password" Required="true" autocomplete="off"></asp:TextBox>
        <i class="fa-solid fa-lock input-icon"></i>
        <i class="fa-solid fa-eye-slash toggle-eye" id="togglePasswordBtn"></i>
    </div>

    <div class="input-group-custom">
        <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Confirm New Password" Required="true" autocomplete="off"></asp:TextBox>
        <i class="fa-solid fa-key input-icon"></i>
        <i class="fa-solid fa-eye-slash toggle-eye" id="toggleConfirmPasswordBtn"></i>
    </div>

    <asp:Button ID="btnReset" runat="server" Text="Update Password" CssClass="btn-auth-submit" OnClick="btnReset_Click" />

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
