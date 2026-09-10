<%@ Page Title="Forgot Password" Language="C#" MasterPageFile="~/Layouts/Guest.master" AutoEventWireup="true" CodeBehind="ForgotPassword.aspx.cs" Inherits="banking_frontend.Auth.ForgotPassword" %>

<asp:Content ID="Content1" ContentPlaceHolderID="GuestHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/ForgotPassword.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="GuestContent" runat="server">
    <!-- Form Panel -->
    <asp:Panel ID="pnlForm" runat="server">
        <h2 class="auth-title">Password Recovery</h2>
        <p class="auth-subtitle">Enter your registered email address and we will initiate the recovery protocol.</p>

        <!-- Error Alert Banner -->
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- Form Fields -->
        <div class="form-group-custom">
            <div class="input-group-custom">
                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control-custom" placeholder="Enter your email address" autocomplete="email"></asp:TextBox>
                <i class="fa-solid fa-envelope input-icon"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvEmail" runat="server" 
                ControlToValidate="txtEmail" 
                ErrorMessage="Email address is required." 
                CssClass="error-message" 
                Display="Dynamic" 
                EnableClientScript="false"></asp:RequiredFieldValidator>
            <asp:RegularExpressionValidator ID="revEmail" runat="server" 
                ControlToValidate="txtEmail" 
                ValidationExpression="^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$" 
                ErrorMessage="Invalid email format." 
                CssClass="error-message" 
                Display="Dynamic" 
                EnableClientScript="false"></asp:RegularExpressionValidator>
        </div>

        <asp:Button ID="btnSendRequest" runat="server" Text="Send Recovery Instructions" CssClass="btn-auth-submit" OnClick="btnSendRequest_Click" formnovalidate="formnovalidate" />
    </asp:Panel>

    <!-- Success Confirmation Panel -->
    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="success-panel">
        <div class="success-icon-wrapper">
            <i class="fa-regular fa-paper-plane"></i>
        </div>
        <h2 class="auth-title">Token Dispatched</h2>
        <p class="auth-subtitle" style="margin-bottom: 2rem;">
            A temporary single-use password recovery token has been sent to your email box. Please verify your messages to proceed.
        </p>
    </asp:Panel>

    <div class="auth-footer-link">
        <a href="Login.aspx" style="font-weight: 600;"><i class="fa-solid fa-arrow-left" style="margin-right: 6px;"></i> Back to Sign In</a>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="GuestScripts" runat="server">
</asp:Content>
