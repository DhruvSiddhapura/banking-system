<%@ Page Title="Admin Profile" Language="C#" MasterPageFile="~/Layouts/Admin.master" AutoEventWireup="true" CodeBehind="Profile.aspx.cs" Inherits="banking_frontend.Admin.AdminProfile" %>

<asp:Content ID="Content1" ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Admin/Profile.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="AdminContent" runat="server">
    <div class="profile-container">

        <!-- 1. Header -->
        <div class="profile-header">
            <h1>My Administrator Profile</h1>
            <p>Personal Settings & Security Monitoring</p>
        </div>

        <!-- Success & Error Banners -->
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success">
            <i class="fa-solid fa-circle-check"></i>
            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
        </asp:Panel>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- 2. Hero Section -->
        <div class="profile-hero">
            <div class="avatar-box">
                <asp:Image ID="imgAvatar" runat="server" CssClass="avatar-image" Visible="false" />
                <i ID="iAvatarPlaceholder" runat="server" class="fa-solid fa-user-tie avatar-placeholder"></i>
            </div>
            
            <div class="hero-details">
                <h2 class="hero-name"><asp:Literal ID="litHeroName" runat="server"></asp:Literal></h2>
                <div class="hero-meta-row">
                    <div class="hero-meta-item"><i class="fa-solid fa-id-badge"></i> ID: #<asp:Literal ID="litHeroId" runat="server"></asp:Literal></div>
                    <div class="hero-meta-item"><i class="fa-solid fa-user-shield"></i> Username: <asp:Literal ID="litHeroUsername" runat="server"></asp:Literal></div>
                    <div class="hero-meta-item"><i class="fa-solid fa-network-wired"></i> Department: <span class="account-type-badge badge-savings" style="font-size: 0.72rem; padding: 2px 8px; font-weight: 600; display: inline-flex; align-items: center; gap: 4px; text-transform: uppercase; border-radius: 6px;"><asp:Literal ID="litHeroRole" runat="server"></asp:Literal></span></div>
                </div>
                <div class="hero-meta-row" style="margin-top: 4px;">
                    <div class="hero-meta-item"><i class="fa-solid fa-envelope"></i> <asp:Literal ID="litHeroEmail" runat="server"></asp:Literal></div>
                    <div class="hero-meta-item"><i class="fa-solid fa-phone"></i> <asp:Literal ID="litHeroPhone" runat="server"></asp:Literal></div>
                    <div class="hero-meta-item"><i class="fa-solid fa-clock"></i> Last Login: <asp:Literal ID="litHeroLastLogin" runat="server"></asp:Literal></div>
                </div>
            </div>

            <div class="hero-actions">
                <asp:LinkButton ID="btnToggleEdit" runat="server" CssClass="btn-action btn-action-secondary" OnClick="btnToggleEdit_Click">
                    <i class="fa-solid fa-pen-to-square"></i> Edit Profile Data
                </asp:LinkButton>
                
                <asp:Panel ID="pnlAvatarUpload" runat="server" CssClass="avatar-upload-box" style="margin-top:4px;">
                    <asp:TextBox ID="txtAvatarUrl" runat="server" CssClass="form-control-custom" placeholder="Avatar image URL..." style="margin-bottom:0; font-size:0.75rem; padding:6px 10px;"></asp:TextBox>
                    <asp:LinkButton ID="btnSaveAvatar" runat="server" CssClass="btn-action btn-action-primary" OnClick="btnSaveAvatar_Click" style="font-size:0.75rem; padding:6px 12px;">
                        Set
                    </asp:LinkButton>
                </asp:Panel>
            </div>
        </div>

        <!-- 3. Account Summary -->
        <div class="summary-grid">
            <div class="summary-card">
                <span class="summary-label">Authority Level</span>
                <span class="summary-value" style="color:var(--accent-gold);"><asp:Literal ID="litSumRole" runat="server">N/A</asp:Literal></span>
            </div>
            <div class="summary-card">
                <span class="summary-label">Account Status</span>
                <span class="summary-value" style="color:var(--accent-success);"><asp:Literal ID="litSumStatus" runat="server">N/A</asp:Literal></span>
            </div>
            <div class="summary-card">
                <span class="summary-label">Date Joined</span>
                <span class="summary-value"><asp:Literal ID="litSumJoined" runat="server">N/A</asp:Literal></span>
            </div>
            <div class="summary-card">
                <span class="summary-label">Password Age</span>
                <span class="summary-value"><asp:Literal ID="litSumPassAge" runat="server">N/A</asp:Literal></span>
            </div>
            <div class="summary-card">
                <span class="summary-label">Locked Status</span>
                <span class="summary-value"><asp:Literal ID="litSumLocked" runat="server">N/A</asp:Literal></span>
            </div>
            <div class="summary-card">
                <span class="summary-label">Failed Logins</span>
                <span class="summary-value" style="color:var(--accent-danger);"><asp:Literal ID="litSumFailedAttempts" runat="server">0</asp:Literal></span>
            </div>
        </div>

        <!-- 4. Split Settings Grid -->
        <div class="settings-grid">

            <!-- Left Panel: Personal Information (Editable) -->
            <div class="settings-card">
                <div class="card-header"><i class="fa-solid fa-address-card"></i> Personal Information</div>
                <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                
                <asp:PlaceHolder ID="phPersonalReadOnly" runat="server">
                    <div style="display:flex; flex-direction:column; gap:1rem;">
                        <div class="uptime-panel">
                            <div class="uptime-item"><span class="uptime-label">First Name</span><span class="uptime-value"><asp:Literal ID="litViewFirstName" runat="server"></asp:Literal></span></div>
                            <div class="uptime-item"><span class="uptime-label">Last Name</span><span class="uptime-value"><asp:Literal ID="litViewLastName" runat="server"></asp:Literal></span></div>
                            <div class="uptime-item"><span class="uptime-label">Contact Email</span><span class="uptime-value"><asp:Literal ID="litViewEmail" runat="server"></asp:Literal></span></div>
                            <div class="uptime-item"><span class="uptime-label">Phone Number</span><span class="uptime-value"><asp:Literal ID="litViewPhone" runat="server"></asp:Literal></span></div>
                        </div>
                        <p style="font-size:0.75rem; color:var(--text-muted);">Contact email and phone parameters are used to route bank system diagnostics alerts.</p>
                    </div>
                </asp:PlaceHolder>

                <asp:PlaceHolder ID="phPersonalEdit" runat="server" Visible="false">
                    <div class="form-row">
                        <div class="form-group-custom">
                            <label class="label-custom">First Name</label>
                            <asp:TextBox ID="txtFirstName" runat="server" CssClass="form-control-custom"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvFirstName" runat="server" ControlToValidate="txtFirstName" ErrorMessage="First name is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                        </div>
                        <div class="form-group-custom">
                            <label class="label-custom">Last Name</label>
                            <asp:TextBox ID="txtLastName" runat="server" CssClass="form-control-custom"></asp:TextBox>
                            <asp:RequiredFieldValidator ID="rfvLastName" runat="server" ControlToValidate="txtLastName" ErrorMessage="Last name is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                        </div>
                    </div>

                    <div class="form-group-custom">
                        <label class="label-custom">Email Address</label>
                        <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control-custom"></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail" ErrorMessage="Email is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                        <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail" ValidationExpression="^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$" ErrorMessage="Invalid email address format." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                    </div>

                    <div class="form-group-custom">
                        <label class="label-custom">Phone Number</label>
                        <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control-custom"></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvPhone" runat="server" ControlToValidate="txtPhone" ErrorMessage="Phone number is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                        <asp:RegularExpressionValidator ID="revPhone" runat="server" ControlToValidate="txtPhone" ValidationExpression="^[0-9+\-\s]{7,15}$" ErrorMessage="Invalid phone number." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminProfileGroup" />
                    </div>

                    <div class="actions-btn-group" style="margin-top:0.5rem;">
                        <asp:LinkButton ID="btnSavePersonal" runat="server" CssClass="btn-action btn-action-primary" ValidationGroup="AdminProfileGroup" formnovalidate="formnovalidate" OnClick="btnSavePersonal_Click">
                            <i class="fa-solid fa-floppy-disk"></i> Save Changes
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnCancelPersonal" runat="server" CssClass="btn-action btn-action-secondary" OnClick="btnCancelPersonal_Click">
                            Cancel
                        </asp:LinkButton>
                    </div>
                </asp:PlaceHolder>
            </div>

            <!-- Right Panel: Security & Password Settings -->
            <div class="settings-card">
                <div class="card-header"><i class="fa-solid fa-shield-halved"></i> Change Security Password</div>
                <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                
                <div class="form-group-custom">
                    <label class="label-custom">Current Password</label>
                    <asp:TextBox ID="txtCurrentPassword" runat="server" CssClass="form-control-custom" TextMode="Password" placeholder="Confirm current credentials..."></asp:TextBox>
                    <asp:RequiredFieldValidator ID="rfvCurrentPassword" runat="server" ControlToValidate="txtCurrentPassword" ErrorMessage="Current password is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminPasswordGroup" />
                </div>

                <div class="form-row">
                    <div class="form-group-custom">
                        <label class="label-custom">New Password</label>
                        <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control-custom" TextMode="Password" placeholder="Minimum 8 characters..."></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" ControlToValidate="txtNewPassword" ErrorMessage="New password is required." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminPasswordGroup" />
                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server" ControlToValidate="txtNewPassword" ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$" ErrorMessage="Password must be at least 8 chars with uppercase, lowercase, number & special char." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminPasswordGroup" />
                    </div>
                    <div class="form-group-custom">
                        <label class="label-custom">Confirm New Password</label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control-custom" TextMode="Password" placeholder="Verify matches..."></asp:TextBox>
                        <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ErrorMessage="Please confirm new password." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminPasswordGroup" />
                        <asp:CompareValidator ID="cvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ControlToCompare="txtNewPassword" ErrorMessage="Passwords do not match." Display="Dynamic" CssClass="error-message" EnableClientScript="false" ValidationGroup="AdminPasswordGroup" />
                    </div>
                </div>

                <div class="actions-btn-group" style="margin-top:0.25rem;">
                    <asp:LinkButton ID="btnChangePassword" runat="server" CssClass="btn-action btn-action-danger" ValidationGroup="AdminPasswordGroup" formnovalidate="formnovalidate" OnClick="btnChangePassword_Click">
                        <i class="fa-solid fa-lock"></i> Update Password
                    </asp:LinkButton>
                </div>
            </div>

        </div>

        <!-- 5. Preferences & Session Activity -->
        <div class="settings-grid">
            
            <!-- theme preference -->
            <div class="settings-card">
                <div class="card-header"><i class="fa-solid fa-palette"></i> Portal Preferences</div>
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
                <asp:HiddenField ID="hfTheme" runat="server" ClientIDMode="Static" Value="dark" />
            </div>

            <!-- session logs footprint -->
            <div class="settings-card">
                <div class="card-header"><i class="fa-solid fa-clock-rotate-left"></i> Session & Security Activity</div>
                <hr style="border: none; border-top: 4px solid var(--accent-primary); margin: 0.6rem 0.25rem 1.25rem; border-radius: 2px;" />
                <div class="uptime-panel">
                    <div class="uptime-item">
                        <span class="uptime-label">Session Login Timestamp</span>
                        <span class="uptime-value" id="lblLoginTime"><asp:Literal ID="litActCurrentLogin" runat="server"></asp:Literal></span>
                    </div>
                    <div class="uptime-item">
                        <span class="uptime-label">Last Database Session</span>
                        <span class="uptime-value"><asp:Literal ID="litActLastLogin" runat="server"></asp:Literal></span>
                    </div>
                    <div class="uptime-item">
                        <span class="uptime-label">Current Session Duration</span>
                        <span class="uptime-value" style="color:var(--accent-success);" id="session-duration-ticker">00h 00m 00s</span>
                    </div>
                    <div class="uptime-item">
                        <span class="uptime-label">Security Parameters Changed</span>
                        <span class="uptime-value"><asp:Literal ID="litActLastPassChange" runat="server"></asp:Literal></span>
                    </div>
                </div>
            </div>

        </div>

    </div>

    <!-- Active session duration ticker script -->
    <script type="text/javascript">
        document.addEventListener("DOMContentLoaded", function () {
            var loginTimeStr = '<%= Convert.ToString(Session["LoginTime"]) %>';
            if (!loginTimeStr) return;

            var loginTime = new Date(loginTimeStr);

            function updateTicker() {
                var now = new Date();
                var diff = Math.max(0, now - loginTime);

                var secs = Math.floor(diff / 1000) % 60;
                var mins = Math.floor(diff / 60000) % 60;
                var hours = Math.floor(diff / 3600000);

                var pad = function (num) { return num < 10 ? '0' + num : num; };
                
                var tickerEl = document.getElementById("session-duration-ticker");
                if (tickerEl) {
                    tickerEl.innerText = pad(hours) + "h " + pad(mins) + "m " + pad(secs) + "s";
                }
            }

            setInterval(updateTicker, 1000);
            updateTicker();
        });
    </script>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="AdminScripts" runat="server">
    <script type="text/javascript">
        function setPortalTheme(theme) {
            localStorage.setItem("theme", theme);
            document.documentElement.setAttribute("data-theme", theme);
            
            // Set hidden field value for backend saving
            var hf = document.getElementById("hfTheme");
            if (hf) hf.value = theme;
            
            // Toggle active classes
            document.querySelectorAll(".theme-select-btn").forEach(function(btn) {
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
        document.addEventListener("DOMContentLoaded", function() {
            var theme = localStorage.getItem("theme") || "dark";
            setPortalTheme(theme);
        });
    </script>
</asp:Content>
