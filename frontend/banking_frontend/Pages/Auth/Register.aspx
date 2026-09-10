<%@ Page Title="Create Account" Language="C#" MasterPageFile="~/Layouts/Guest.master" AutoEventWireup="true" CodeBehind="Register.aspx.cs" Inherits="banking_frontend.Auth.Register" %>

<asp:Content ID="Content1" ContentPlaceHolderID="GuestHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/Register.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="GuestContent" runat="server">
    <!-- Progress Indicator -->
    <div class="progress-steps-bar">
        <div class="progress-step-node active" id="node1">1</div>
        <div class="progress-step-node" id="node2">2</div>
        <div class="progress-step-node" id="node3">3</div>
    </div>

    <!-- Success Alert Banner -->
    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success" style="background-color: rgba(16, 185, 129, 0.1); border: 1px solid rgba(16, 185, 129, 0.2); color: #a7f3d0; margin-bottom: 1.5rem;">
        <i class="fa-solid fa-circle-check"></i>
        <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Error Alert Banner -->
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
        <i class="fa-solid fa-circle-exclamation"></i>
        <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
    </asp:Panel>

    <!-- Form Steps Wrapper -->
    <asp:Panel ID="pnlFormSteps" runat="server">
        <!-- SECTION 1: Login Account -->
        <div class="register-step active" id="step1">
            <h2 class="auth-title">Login Account</h2>
            <p class="auth-subtitle">Configure your secure online credentials to get started.</p>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control-custom" placeholder="Choose Username" autocomplete="off"></asp:TextBox>
                    <i class="fa-solid fa-user input-icon"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvUsername" runat="server" 
                    ControlToValidate="txtUsername" 
                    ErrorMessage="Username is required." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RequiredFieldValidator>
            </div>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control-custom" placeholder="Email Address" autocomplete="off"></asp:TextBox>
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

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Security Password" autocomplete="off"></asp:TextBox>
                    <i class="fa-solid fa-lock input-icon"></i>
                    <i class="fa-solid fa-eye-slash toggle-eye" id="togglePasswordBtn"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvPassword" runat="server" 
                    ControlToValidate="txtPassword" 
                    ErrorMessage="Password is required." 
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
                    <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" CssClass="form-control-custom" placeholder="Confirm Security Password" autocomplete="off"></asp:TextBox>
                    <i class="fa-solid fa-lock input-icon"></i>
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

            <!-- Password validation metrics checklist panel -->
            <div class="password-requirements">
                <div class="password-requirements-title">Password Requirements Checklist:</div>
                <div class="requirement-item invalid" id="reqLength"><i class="fa-solid fa-circle-xmark"></i> At least 8 characters long</div>
                <div class="requirement-item invalid" id="reqUpper"><i class="fa-solid fa-circle-xmark"></i> Contain at least one uppercase letter</div>
                <div class="requirement-item invalid" id="reqDigit"><i class="fa-solid fa-circle-xmark"></i> Contain at least one digit</div>
                <div class="requirement-item invalid" id="reqMatch"><i class="fa-solid fa-circle-xmark"></i> Confirm passwords match</div>
            </div>

            <button type="button" class="btn-auth-submit" id="btnStep1Continue" disabled>Continue</button>
        </div>

        <!-- SECTION 2: Personal Details -->
        <div class="register-step" id="step2">
            <h2 class="auth-title">Personal Profile</h2>
            <p class="auth-subtitle">Verify your identity and home contact information.</p>

            <div style="display: grid; grid-template-columns: 1fr 1fr; gap:0.75rem; margin-bottom:0.75rem;">
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <div class="input-group-custom" style="margin-bottom: 0;">
                        <asp:TextBox ID="txtFirstName" runat="server" CssClass="form-control-custom" placeholder="First Name" autocomplete="given-name"></asp:TextBox>
                        <i class="fa-solid fa-signature input-icon"></i>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvFirstName" runat="server" 
                        ControlToValidate="txtFirstName" 
                        ErrorMessage="First Name is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                </div>
                <div class="form-group-custom" style="margin-bottom: 0;">
                    <div class="input-group-custom" style="margin-bottom: 0;">
                        <asp:TextBox ID="txtLastName" runat="server" CssClass="form-control-custom" placeholder="Last Name" autocomplete="family-name"></asp:TextBox>
                        <i class="fa-solid fa-signature input-icon"></i>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvLastName" runat="server" 
                        ControlToValidate="txtLastName" 
                        ErrorMessage="Last Name is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                </div>
            </div>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-control-custom">
                        <asp:ListItem Value="" Text="Select Gender" Disabled="true" Selected="true"></asp:ListItem>
                        <asp:ListItem Value="Male" Text="Male"></asp:ListItem>
                        <asp:ListItem Value="Female" Text="Female"></asp:ListItem>
                        <asp:ListItem Value="Other" Text="Other"></asp:ListItem>
                    </asp:DropDownList>
                    <i class="fa-solid fa-venus-mars input-icon"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvGender" runat="server" 
                    ControlToValidate="ddlGender" 
                    InitialValue="" 
                    ErrorMessage="Please select your gender." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RequiredFieldValidator>
            </div>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtDOB" runat="server" TextMode="Date" CssClass="form-control-custom" placeholder="Date of Birth"></asp:TextBox>
                    <i class="fa-solid fa-calendar input-icon"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvDOB" runat="server" 
                    ControlToValidate="txtDOB" 
                    ErrorMessage="Date of birth is required." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RequiredFieldValidator>
            </div>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control-custom" placeholder="Phone Number (e.g. 9876543210)" autocomplete="tel"></asp:TextBox>
                    <i class="fa-solid fa-phone input-icon"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvPhone" runat="server" 
                    ControlToValidate="txtPhone" 
                    ErrorMessage="Phone number is required." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RequiredFieldValidator>
                <asp:RegularExpressionValidator ID="revPhone" runat="server" 
                    ControlToValidate="txtPhone" 
                    ValidationExpression="^\+?[0-9\-\s\(\)]{7,15}$" 
                    ErrorMessage="Invalid phone number format." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RegularExpressionValidator>
            </div>

            <div class="input-group-custom">
                <asp:DropDownList ID="ddlCustomerType" runat="server" CssClass="form-control-custom">
                    <asp:ListItem Value="Individual" Text="Individual Client" Selected="true"></asp:ListItem>
                    <asp:ListItem Value="Corporate" Text="Corporate Client"></asp:ListItem>
                </asp:DropDownList>
                <i class="fa-solid fa-building input-icon"></i>
            </div>

            <!-- Address Fields inside Step 2 -->
            <div style="margin-top: 1.5rem; border-top: 1px dashed var(--glass-border); padding-top: 1.25rem;">
                <h4 style="font-size: 0.9rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1rem; display:flex; align-items:center; gap:6px;"><i class="fa-solid fa-house-user" style="color:var(--accent-primary);"></i> Residential Address Details</h4>
                
                <div class="form-group-custom">
                    <div class="input-group-custom">
                        <asp:TextBox ID="txtAddrLine1" runat="server" CssClass="form-control-custom" placeholder="Address Line 1" autocomplete="address-line1"></asp:TextBox>
                        <i class="fa-solid fa-map-pin input-icon"></i>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvAddrLine1" runat="server" 
                        ControlToValidate="txtAddrLine1" 
                        ErrorMessage="Address Line 1 is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                </div>

                <div class="input-group-custom">
                    <asp:TextBox ID="txtAddrLine2" runat="server" CssClass="form-control-custom" placeholder="Address Line 2 (Optional)" autocomplete="address-line2"></asp:TextBox>
                    <i class="fa-solid fa-map-location-dot input-icon"></i>
                </div>

                <div style="display: grid; grid-template-columns: 1fr 1fr; gap:0.75rem; margin-bottom:0.75rem;">
                    <div class="form-group-custom" style="margin-bottom: 0;">
                        <div class="input-group-custom" style="margin-bottom: 0;">
                            <asp:TextBox ID="txtAddrCity" runat="server" CssClass="form-control-custom" placeholder="City" autocomplete="address-level2"></asp:TextBox>
                            <i class="fa-solid fa-city input-icon"></i>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvAddrCity" runat="server" 
                            ControlToValidate="txtAddrCity" 
                            ErrorMessage="City is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                    </div>
                    <div class="form-group-custom" style="margin-bottom: 0;">
                        <div class="input-group-custom" style="margin-bottom: 0;">
                            <asp:TextBox ID="txtAddrState" runat="server" CssClass="form-control-custom" placeholder="State/Region" autocomplete="address-level1"></asp:TextBox>
                            <i class="fa-solid fa-globe input-icon"></i>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvAddrState" runat="server" 
                            ControlToValidate="txtAddrState" 
                            ErrorMessage="State is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                    </div>
                </div>

                <div style="display: grid; grid-template-columns: 1fr 1.2fr; gap:0.75rem; margin-bottom:1.5rem;">
                    <div class="form-group-custom" style="margin-bottom: 0;">
                        <div class="input-group-custom" style="margin-bottom: 0;">
                            <asp:TextBox ID="txtAddrPostal" runat="server" CssClass="form-control-custom" placeholder="Postal Code" autocomplete="postal-code"></asp:TextBox>
                            <i class="fa-solid fa-envelopes-bulk input-icon"></i>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvAddrPostal" runat="server" 
                            ControlToValidate="txtAddrPostal" 
                            ErrorMessage="Postal Code is required." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RequiredFieldValidator>
                        <asp:RegularExpressionValidator ID="revAddrPostal" runat="server" 
                            ControlToValidate="txtAddrPostal" 
                            ValidationExpression="^[a-zA-Z0-9\s\-]{3,10}$" 
                            ErrorMessage="Invalid postal code." 
                            CssClass="error-message" 
                            Display="Dynamic" 
                            EnableClientScript="false"></asp:RegularExpressionValidator>
                    </div>
                    <div class="input-group-custom" style="margin-bottom: 0;">
                        <asp:DropDownList ID="ddlAddrType" runat="server" CssClass="form-control-custom">
                            <asp:ListItem Value="Permanent" Text="Permanent Address" Selected="true"></asp:ListItem>
                            <asp:ListItem Value="Current" Text="Current Address"></asp:ListItem>
                            <asp:ListItem Value="Office" Text="Office Address"></asp:ListItem>
                        </asp:DropDownList>
                        <i class="fa-solid fa-tags input-icon"></i>
                    </div>
                </div>
            </div>

            <div class="step-buttons-grid">
                <button type="button" class="btn-step-secondary" id="btnStep2Back">Back</button>
                <button type="button" class="btn-auth-submit" style="margin-top: 0;" id="btnStep2Continue" disabled>Continue</button>
            </div>
        </div>

        <!-- SECTION 3: Account Details -->
        <div class="register-step" id="step3">
            <h2 class="auth-title">Account Details</h2>
            <p class="auth-subtitle">Configure your initial digital deposit and currency settings.</p>

            <div class="input-group-custom">
                <asp:DropDownList ID="ddlAccountType" runat="server" CssClass="form-control-custom">
                    <asp:ListItem Value="Savings" Text="Savings Yield Account (4.00% APY)" Selected="true"></asp:ListItem>
                    <asp:ListItem Value="Checking" Text="Checking Current Account"></asp:ListItem>
                </asp:DropDownList>
                <i class="fa-solid fa-piggy-bank input-icon"></i>
            </div>

            <div class="form-group-custom">
                <div class="input-group-custom">
                    <asp:TextBox ID="txtInitialDeposit" runat="server" CssClass="form-control-custom" placeholder="Initial Deposit Amount (Min &#8377;100)"></asp:TextBox>
                    <i class="fa-solid fa-sack-dollar input-icon"></i>
                </div>
                <asp:RequiredFieldValidator ID="rfvInitialDeposit" runat="server" 
                    ControlToValidate="txtInitialDeposit" 
                    ErrorMessage="Initial deposit amount is required." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RequiredFieldValidator>
                <asp:RangeValidator ID="rvInitialDeposit" runat="server" 
                    ControlToValidate="txtInitialDeposit" 
                    MinimumValue="100" 
                    MaximumValue="100000000" 
                    Type="Double" 
                    ErrorMessage="Initial deposit must be at least ₹100." 
                    CssClass="error-message" 
                    Display="Dynamic" 
                    EnableClientScript="false"></asp:RangeValidator>
            </div>

            <div class="input-group-custom">
                <asp:DropDownList ID="ddlCurrency" runat="server" CssClass="form-control-custom">
                    <asp:ListItem Value="INR" Text="Indian Rupee (INR)" Selected="true"></asp:ListItem>
                    <asp:ListItem Value="EUR" Text="Euro (EUR)"></asp:ListItem>
                    <asp:ListItem Value="GBP" Text="British Pound (GBP)"></asp:ListItem>
                </asp:DropDownList>
                <i class="fa-solid fa-coins input-icon"></i>
            </div>

            <!-- KYC Document Details -->
            <div style="background: rgba(255, 255, 255, 0.01); border: 1px solid var(--glass-border); padding: 1.25rem; border-radius: 12px; margin-bottom: 1.25rem; margin-top: 1.5rem;">
                <h4 style="font-size: 0.9rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.75rem;"><i class="fa-solid fa-address-card" style="color: var(--accent-primary); margin-right: 6px;"></i> KYC Identity Documents</h4>
                
                <div class="form-group-custom">
                    <div class="input-group-custom">
                        <asp:TextBox ID="txtPAN" runat="server" CssClass="form-control-custom" placeholder="PAN Number * (10 Characters)" MaxLength="10"></asp:TextBox>
                        <i class="fa-solid fa-id-card input-icon"></i>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvPAN" runat="server" 
                        ControlToValidate="txtPAN" 
                        ErrorMessage="PAN Number is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revPAN" runat="server" 
                        ControlToValidate="txtPAN" 
                        ValidationExpression="^[a-zA-Z0-9]{10}$" 
                        ErrorMessage="PAN must be exactly 10 alphanumeric characters." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RegularExpressionValidator>
                </div>
                
                <div class="form-group-custom">
                    <div class="input-group-custom">
                        <asp:TextBox ID="txtAadhaar" runat="server" CssClass="form-control-custom" placeholder="Aadhaar Number * (12 Digits)" MaxLength="12"></asp:TextBox>
                        <i class="fa-solid fa-fingerprint input-icon"></i>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvAadhaar" runat="server" 
                        ControlToValidate="txtAadhaar" 
                        ErrorMessage="Aadhaar Number is required." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RequiredFieldValidator>
                    <asp:RegularExpressionValidator ID="revAadhaar" runat="server" 
                        ControlToValidate="txtAadhaar" 
                        ValidationExpression="^\d{12}$" 
                        ErrorMessage="Aadhaar must be exactly 12 digits." 
                        CssClass="error-message" 
                        Display="Dynamic" 
                        EnableClientScript="false"></asp:RegularExpressionValidator>
                </div>
                
                <div class="input-group-custom">
                    <asp:TextBox ID="txtDrivingLicence" runat="server" CssClass="form-control-custom" placeholder="Driving Licence Number (Optional)"></asp:TextBox>
                    <i class="fa-solid fa-id-badge input-icon"></i>
                </div>
                
                <div class="input-group-custom">
                    <asp:TextBox ID="txtPassport" runat="server" CssClass="form-control-custom" placeholder="Passport Number (Optional)"></asp:TextBox>
                    <i class="fa-solid fa-passport input-icon"></i>
                </div>
            </div>

            <div class="step-buttons-grid">
                <button type="button" class="btn-step-secondary" id="btnStep3Back">Back</button>
                <asp:Button ID="btnRegister" runat="server" Text="Submit Application" CssClass="btn-auth-submit" style="margin-top: 0;" OnClick="btnRegister_Click" Enabled="false" formnovalidate="formnovalidate" />
            </div>
        </div>
    </asp:Panel>

    <!-- OTP Verification Section -->
    <asp:Panel ID="pnlOtpVerification" runat="server" Visible="false" style="margin-bottom: 2rem;">
        <h2 class="auth-title">Email Verification</h2>
        <p class="auth-subtitle">We have sent a 6-digit verification code to your email <strong style="color: var(--accent-primary);"><asp:Literal ID="litEmailSent" runat="server"></asp:Literal></strong>. Please enter it below to verify your account registration.</p>

        <div class="form-group-custom" style="margin-bottom: 1.5rem;">
            <div class="input-group-custom">
                <asp:TextBox ID="txtOtpCode" runat="server" CssClass="form-control-custom" placeholder="Enter 6-Digit OTP Code" MaxLength="6" style="text-align: center; letter-spacing: 6px; font-weight: 700; font-size: 1.3rem; padding-left: 14px !important;"></asp:TextBox>
                <i class="fa-solid fa-key input-icon" style="display: none;"></i>
            </div>
            <asp:RequiredFieldValidator ID="rfvOtpCode" runat="server" 
                ControlToValidate="txtOtpCode" 
                ErrorMessage="OTP code is required." 
                CssClass="error-message" 
                Display="Dynamic" 
                EnableClientScript="false"></asp:RequiredFieldValidator>
            <asp:RegularExpressionValidator ID="revOtpCode" runat="server" 
                ControlToValidate="txtOtpCode" 
                ValidationExpression="^\d{6}$" 
                ErrorMessage="OTP must be exactly 6 digits." 
                CssClass="error-message" 
                Display="Dynamic" 
                EnableClientScript="false"></asp:RegularExpressionValidator>
        </div>

        <div class="step-buttons-grid">
            <asp:Button ID="btnVerifyOtp" runat="server" Text="Verify & Submit Application" CssClass="btn-auth-submit" style="margin-top: 0;" OnClick="btnVerifyOtp_Click" formnovalidate="formnovalidate" />
        </div>
    </asp:Panel>

    <div class="auth-footer-link">
        <span>Already have an account?</span>
        <a href="Login.aspx" style="font-weight: 600;">Sign In</a>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="GuestScripts" runat="server">
    <script type="text/javascript">
        document.addEventListener("DOMContentLoaded", function () {
            // Steps navigation variables
            var currentStep = 1;
            
            var step1 = document.getElementById("step1");
            var step2 = document.getElementById("step2");
            var step3 = document.getElementById("step3");

            var node1 = document.getElementById("node1");
            var node2 = document.getElementById("node2");
            var node3 = document.getElementById("node3");

            // Input elements for validation
            // Step 1
            var username = document.getElementById('<%= txtUsername.ClientID %>');
            var email = document.getElementById('<%= txtEmail.ClientID %>');
            var password = document.getElementById('<%= txtPassword.ClientID %>');
            var confirmPassword = document.getElementById('<%= txtConfirmPassword.ClientID %>');
            var btnStep1Continue = document.getElementById("btnStep1Continue");

            var reqLength = document.getElementById("reqLength");
            var reqUpper = document.getElementById("reqUpper");
            var reqDigit = document.getElementById("reqDigit");
            var reqMatch = document.getElementById("reqMatch");

            // Step 2
            var firstName = document.getElementById('<%= txtFirstName.ClientID %>');
            var lastName = document.getElementById('<%= txtLastName.ClientID %>');
            var gender = document.getElementById('<%= ddlGender.ClientID %>');
            var dob = document.getElementById('<%= txtDOB.ClientID %>');
            var phone = document.getElementById('<%= txtPhone.ClientID %>');
            var customerType = document.getElementById('<%= ddlCustomerType.ClientID %>');
            var addrLine1 = document.getElementById('<%= txtAddrLine1.ClientID %>');
            var addrCity = document.getElementById('<%= txtAddrCity.ClientID %>');
            var addrState = document.getElementById('<%= txtAddrState.ClientID %>');
            var addrPostal = document.getElementById('<%= txtAddrPostal.ClientID %>');
            var addrType = document.getElementById('<%= ddlAddrType.ClientID %>');
            var btnStep2Continue = document.getElementById("btnStep2Continue");

            // Step 3
            var initialDeposit = document.getElementById('<%= txtInitialDeposit.ClientID %>');
            var btnRegister = document.getElementById('<%= btnRegister.ClientID %>');
            var pan = document.getElementById('<%= txtPAN.ClientID %>');
            var aadhaar = document.getElementById('<%= txtAadhaar.ClientID %>');
            var dl = document.getElementById('<%= txtDrivingLicence.ClientID %>');
            var passport = document.getElementById('<%= txtPassport.ClientID %>');

            // Set up triggers
            function initTriggers() {
                var step1Inputs = [username, email, password, confirmPassword];
                step1Inputs.forEach(function (inp) {
                    if (inp) {
                        inp.addEventListener("input", validateStep1);
                    }
                });

                var step2Inputs = [firstName, lastName, gender, dob, phone, customerType, addrLine1, addrCity, addrState, addrPostal, addrType];
                step2Inputs.forEach(function (inp) {
                    if (inp) {
                        if (inp.tagName === "SELECT") {
                            inp.addEventListener("change", validateStep2);
                        } else {
                            inp.addEventListener("input", validateStep2);
                        }
                    }
                });

                if (initialDeposit) initialDeposit.addEventListener("input", validateStep3);
                if (pan) pan.addEventListener("input", validateStep3);
                if (aadhaar) aadhaar.addEventListener("input", validateStep3);
                if (dl) dl.addEventListener("input", validateStep3);
                if (passport) passport.addEventListener("input", validateStep3);

                // Nav button bindings
                if (btnStep1Continue) {
                    btnStep1Continue.addEventListener("click", function() {
                        if (validateStep1()) {
                            transitionStep(1, 2);
                        }
                    });
                }

                var btnStep2Back = document.getElementById("btnStep2Back");
                if (btnStep2Back) {
                    btnStep2Back.addEventListener("click", function() {
                        transitionStep(2, 1);
                    });
                }

                if (btnStep2Continue) {
                    btnStep2Continue.addEventListener("click", function() {
                        if (validateStep2()) {
                            transitionStep(2, 3);
                        }
                    });
                }

                var btnStep3Back = document.getElementById("btnStep3Back");
                if (btnStep3Back) {
                    btnStep3Back.addEventListener("click", function() {
                        transitionStep(3, 2);
                    });
                }
            }

            // Step 1 Validation
            function validateStep1() {
                if (!password || !confirmPassword || !email || !username) return false;
                var val = password.value;
                var confVal = confirmPassword.value;

                var isLen = val.length >= 8;
                var isUp = /[A-Z]/.test(val);
                var isDig = /[0-9]/.test(val);
                var isMatch = val === confVal && val.length > 0;

                // Length Check
                if (isLen) setCheckState(reqLength, true); else setCheckState(reqLength, false);
                // Uppercase Check
                if (isUp) setCheckState(reqUpper, true); else setCheckState(reqUpper, false);
                // Digit Check
                if (isDig) setCheckState(reqDigit, true); else setCheckState(reqDigit, false);
                // Match Check
                if (isMatch) setCheckState(reqMatch, true); else setCheckState(reqMatch, false);

                var isEmailValid = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.value.trim());
                var isUserValid = username.value.trim().length >= 3;

                var valid = isLen && isUp && isDig && isMatch && isEmailValid && isUserValid;
                if (btnStep1Continue) {
                    btnStep1Continue.disabled = !valid;
                }
                return valid;
            }

            // Step 2 Validation
            function validateStep2() {
                if (!firstName || !lastName || !gender || !dob || !phone || !addrLine1 || !addrCity || !addrState || !addrPostal) return false;
                var isFN = firstName.value.trim().length >= 1;
                var isLN = lastName.value.trim().length >= 1;
                var isGen = gender.value !== "";
                var isDobVal = dob.value !== "";
                
                // Phone check matches standard formats (+ and digits)
                var phoneVal = phone.value.trim();
                var isPhone = phoneVal.length >= 7 && /^\+?[0-9\-\s\(\)]+$/.test(phoneVal);

                var isLine1 = addrLine1.value.trim().length >= 1;
                var isCity = addrCity.value.trim().length >= 1;
                var isState = addrState.value.trim().length >= 1;
                var isPostal = addrPostal.value.trim().length >= 1;

                var valid = isFN && isLN && isGen && isDobVal && isPhone && isLine1 && isCity && isState && isPostal;
                if (btnStep2Continue) {
                    btnStep2Continue.disabled = !valid;
                }
                return valid;
            }

            // Step 3 Validation
            function validateStep3() {
                if (!initialDeposit || !btnRegister || !pan || !aadhaar) return false;
                var depVal = parseFloat(initialDeposit.value);
                var isDep = !isNaN(depVal) && depVal >= 100;
                
                var panVal = pan.value.trim();
                var isPan = panVal.length === 10;
                
                var aadhaarVal = aadhaar.value.trim();
                var isAadhaar = aadhaarVal.length === 12 && /^\d+$/.test(aadhaarVal);
                
                var valid = isDep && isPan && isAadhaar;
                
                if (valid) {
                    btnRegister.disabled = false;
                    btnRegister.removeAttribute("disabled");
                } else {
                    btnRegister.disabled = true;
                    btnRegister.setAttribute("disabled", "disabled");
                }
                return valid;
            }

            // Utility checks
            function setCheckState(el, isValid) {
                if (isValid) {
                    el.classList.add("valid");
                    el.classList.remove("invalid");
                    el.querySelector("i").className = "fa-solid fa-circle-check";
                } else {
                    el.classList.remove("valid");
                    el.classList.add("invalid");
                    el.querySelector("i").className = "fa-solid fa-circle-xmark";
                }
            }

            // Slide Transitions
            function transitionStep(from, to) {
                var fromPanel = document.getElementById("step" + from);
                var toPanel = document.getElementById("step" + to);

                // Exit animation
                fromPanel.style.opacity = "0";
                fromPanel.style.transform = from < to ? "translateX(-30px)" : "translateX(30px)";

                setTimeout(function() {
                    fromPanel.classList.remove("active");
                    
                    toPanel.classList.add("active");
                    // Force redraw
                    toPanel.offsetWidth;

                    toPanel.style.opacity = "1";
                    toPanel.style.transform = "translateX(0)";

                    // Update nodes progress
                    updateProgressNodes(to);
                }, 350);

                currentStep = to;
            }

            function updateProgressNodes(step) {
                // Node 1
                if (step >= 1) {
                    node1.className = "progress-step-node " + (step > 1 ? "completed" : "active");
                    node1.innerHTML = step > 1 ? '<i class="fa-solid fa-check"></i>' : "1";
                }
                // Node 2
                if (step >= 2) {
                    node2.className = "progress-step-node " + (step > 2 ? "completed" : "active");
                    node2.innerHTML = step > 2 ? '<i class="fa-solid fa-check"></i>' : "2";
                } else {
                    node2.className = "progress-step-node";
                    node2.innerHTML = "2";
                }
                // Node 3
                if (step === 3) {
                    node3.className = "progress-step-node active";
                    node3.innerHTML = "3";
                } else {
                    node3.className = "progress-step-node";
                    node3.innerHTML = "3";
                }
            }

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

            initTriggers();
            // Run initial step validation in case autofill is active
            if (password) {
                validateStep1();
            }
        });
    </script>
</asp:Content>
