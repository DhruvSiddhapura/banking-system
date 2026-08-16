<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="DropDown.ascx.cs" Inherits="banking_frontend.Controls.DropDown" %>

<div class="custom-select-wrapper" id="<%= this.ClientID %>_wrapper">
    <!-- Hidden standard DropDownList for server state and databinding -->
    <asp:DropDownList ID="internalDropdown" runat="server" style="display: none;" OnSelectedIndexChanged="internalDropdown_SelectedIndexChanged">
    </asp:DropDownList>
    
    <!-- Custom Trigger Button -->
    <button type="button" class="form-control-custom custom-select-trigger" id="<%= this.ClientID %>_trigger">
        <span class="custom-select-text">Select option...</span>
        <i class="fa-solid fa-chevron-down custom-select-arrow"></i>
    </button>
    
    <!-- Custom Options List -->
    <div class="custom-select-options-list" id="<%= this.ClientID %>_options">
        <!-- Rendered on client-side dynamically -->
    </div>
</div>

<script type="text/javascript">
    document.addEventListener("DOMContentLoaded", function () {
        initCustomDropdown("<%= this.ClientID %>");
    });
    
    // For UpdatePanels or postbacks, re-initialize
    if (window.Sys && window.Sys.WebForms) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function() {
            initCustomDropdown("<%= this.ClientID %>");
        });
    }
</script>
