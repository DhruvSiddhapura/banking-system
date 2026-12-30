<%@ Page Title="Request Center" Language="C#" MasterPageFile="~/Layouts/Admin.master" AutoEventWireup="true" CodeBehind="CustomerRequests.aspx.cs" Inherits="banking_frontend.Admin.CustomerRequests" %>
<%@ Register Src="~/Controls/Shared/DropDown.ascx" TagPrefix="uc" TagName="DropDown" %>

<asp:Content ID="Content1" ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Admin/CustomerRequests.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="AdminContent" runat="server">
    <div class="request-center-container">
        
        <!-- 1. Greeting & Summary Bar -->
        <div class="summary-header-card">
            <div>
                <h1 style="font-size: 1.5rem; color: var(--text-primary); margin: 0;">System Request Center</h1>
                <p style="color: var(--text-secondary); font-size: 0.85rem; margin-top: 4px;">Review and decide on client KYC registrations, loan agreements, and credential requests.</p>
            </div>
            <div class="header-metric-strip">
                <div class="header-metric-box">
                    <span class="header-metric-label">Pending Requests</span>
                    <span class="header-metric-value" style="color: var(--accent-warning);"><asp:Literal ID="litSumTotal" runat="server">0</asp:Literal> Waiting</span>
                </div>
                <div class="header-metric-box">
                    <span class="header-metric-label">Received Today</span>
                    <span class="header-metric-value"><asp:Literal ID="litSumToday" runat="server">0</asp:Literal> Requests</span>
                </div>
                <div class="header-metric-box">
                    <span class="header-metric-label">Oldest Waiting</span>
                    <span class="header-metric-value" style="color: var(--accent-danger);"><asp:Literal ID="litSumOldest" runat="server">N/A</asp:Literal></span>
                </div>
                <div class="header-metric-box">
                    <span class="header-metric-label">High Priority</span>
                    <span class="header-metric-value" style="text-shadow: 0 0 10px rgba(239, 68, 68, 0.2); color: var(--accent-danger);"><asp:Literal ID="litSumHigh" runat="server">0</asp:Literal> Critical</span>
                </div>
            </div>
        </div>

        <!-- 2. Horizontal Overview Grid -->
        <div class="overview-tiles-row">
            <asp:LinkButton ID="btnTileKyc" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="KYC">
                <div class="tile-label">Pending KYC</div>
                <div class="tile-count"><asp:Literal ID="litCountKyc" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileLoans" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Loan">
                <div class="tile-label">Pending Loans</div>
                <div class="tile-count"><asp:Literal ID="litCountLoans" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileCards" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Card">
                <div class="tile-label">Pending Cards</div>
                <div class="tile-count"><asp:Literal ID="litCountCards" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileReplace" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Card Replacement">
                <div class="tile-label">Replacements</div>
                <div class="tile-count"><asp:Literal ID="litCountReplace" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileUnblock" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Card Unblock">
                <div class="tile-label">Card Unblocks</div>
                <div class="tile-count"><asp:Literal ID="litCountUnblock" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileUnfreeze" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Account Unfreeze">
                <div class="tile-label">Unfreezes</div>
                <div class="tile-count"><asp:Literal ID="litCountUnfreeze" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
            <asp:LinkButton ID="btnTileClosure" runat="server" CssClass="tile-button-card" OnClick="FilterTile_Click" CommandArgument="Account Closure">
                <div class="tile-label">Closure Approvals</div>
                <div class="tile-count"><asp:Literal ID="litCountClosure" runat="server">0</asp:Literal></div>
            </asp:LinkButton>
        </div>

        <!-- 3. Category Tab Bar -->
        <div class="categories-tab-bar">
            <asp:Button ID="btnTabAll" runat="server" Text="All Requests" CssClass="tab-btn active-tab" OnClick="TabSelector_Click" CommandArgument="All" />
            <asp:Button ID="btnTabKYC" runat="server" Text="KYC" CssClass="tab-btn" OnClick="TabSelector_Click" CommandArgument="KYC" />
            <asp:Button ID="btnTabLoans" runat="server" Text="Loans" CssClass="tab-btn" OnClick="TabSelector_Click" CommandArgument="Loan" />
            <asp:Button ID="btnTabCards" runat="server" Text="Cards" CssClass="tab-btn" OnClick="TabSelector_Click" CommandArgument="Card" />
            <asp:Button ID="btnTabAccounts" runat="server" Text="Accounts" CssClass="tab-btn" OnClick="TabSelector_Click" CommandArgument="Account" />
        </div>

        <!-- Feedback Alert Messages -->
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="alert-custom alert-custom-success">
            <i class="fa-solid fa-circle-check"></i>
            <span><asp:Literal ID="litSuccessMsg" runat="server"></asp:Literal></span>
        </asp:Panel>
        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="alert-custom alert-custom-danger">
            <i class="fa-solid fa-circle-exclamation"></i>
            <span><asp:Literal ID="litErrorMsg" runat="server"></asp:Literal></span>
        </asp:Panel>

        <!-- 4 & 5. Workspace Split Layout -->
        <div class="request-workspace-grid">
            
            <!-- Left Panel: Request List -->
            <div class="left-list-container">
                <div class="search-sort-row">
                    <div class="input-group-custom" style="margin-bottom:0; flex-grow:1;">
                        <i class="fa-solid fa-magnifying-glass input-icon"></i>
                        <asp:TextBox ID="txtSearchKey" runat="server" CssClass="form-control-custom" placeholder="Search by customer, request ID..." AutoPostBack="true" OnTextChanged="txtSearchKey_TextChanged"></asp:TextBox>
                    </div>
                    <div style="min-width: 150px;">
                        <uc:DropDown ID="ddlSortOrder" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlSortOrder_SelectedIndexChanged" />
                    </div>
                </div>

                <div class="list-repeater-container">
                    <asp:Repeater ID="rptRequests" runat="server" OnItemCommand="rptRequests_ItemCommand">
                        <ItemTemplate>
                            <asp:LinkButton ID="btnSelectRequest" runat="server" CommandName="SelectRequest" CommandArgument='<%# Eval("RequestId") %>'
                                            CssClass='<%# Eval("RequestId").ToString() == Convert.ToString(Session["SelectedRequestId"]) ? "request-row-card selected-row" : "request-row-card" %>'>
                                <div class="request-row-meta">
                                    <span class='<%# "type-badge badge-type-" + Eval("RequestType").ToString().Split(' ')[0].ToLower() %>'>
                                        <%# Eval("RequestType") %>
                                    </span>
                                    <span class='<%# Eval("Priority").ToString() == "High" ? "priority-badge priority-high" : "priority-badge priority-normal" %>'>
                                        <%# Eval("Priority") %> Priority
                                    </span>
                                </div>
                                <div class="customer-name-label"><%# Eval("CustomerName") %></div>
                                <div class="customer-no-label">ID: <%# Eval("RequestId") %> | Cust No: <%# Eval("CustomerNumber") %></div>
                                <div class="row-summary-text"><%# Eval("SummaryText") %></div>
                                <div style="font-size:0.7rem; color:var(--text-muted); margin-top:0.4rem; text-align:right;">
                                    Submitted: <%# Eval("SubmittedDate", "{0:yyyy-MM-dd HH:mm}") %>
                                </div>
                            </asp:LinkButton>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phEmptyRequestsList" runat="server" Visible="false">
                        <p style="text-align: center; color: var(--text-secondary); padding: 3rem 0; font-size: 0.9rem;">No pending requests waiting in this category.</p>
                    </asp:PlaceHolder>
                </div>
            </div>

            <!-- Right Panel: Selection details & Decision panel -->
            <div class="right-details-card">
                <asp:PlaceHolder ID="phNoSelection" runat="server">
                    <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 380px; text-align: center;">
                        <i class="fa-solid fa-envelope-open-text" style="font-size: 3rem; color: var(--text-muted); margin-bottom: 1rem;"></i>
                        <h3 style="color: var(--text-primary); margin-bottom: 4px;">No Request Selected</h3>
                        <p style="color: var(--text-secondary); font-size: 0.85rem; max-width: 320px;">Choose a pending request card from the queue on the left side to review and record decisions.</p>
                    </div>
                </asp:PlaceHolder>
                <asp:PlaceHolder ID="phSelectionDetails" runat="server" Visible="false">
                    <div style="display:flex; justify-content:space-between; align-items:flex-start; border-bottom: 4px solid rgba(37, 99, 235, 0.25); padding-bottom: 0.8rem; margin-bottom: 1.5rem;">
                        <div>
                            <span style="font-size:0.75rem; text-transform:uppercase; font-weight:700; color:var(--accent-primary); letter-spacing:0.5px;">
                                <asp:Literal ID="litDetType" runat="server">KYC REQUEST</asp:Literal>
                            </span>
                            <h2 style="font-size: 1.25rem; font-weight: 600; color: var(--text-primary); margin-top: 2px;"><asp:Literal ID="litDetName" runat="server">Rahul Sharma</asp:Literal></h2>
                        </div>
                        <span style="font-size:0.75rem; color:var(--text-muted); font-family:monospace;"><asp:Literal ID="litDetId" runat="server">KYC_12</asp:Literal></span>
                    </div>

                    <!-- KYC Details Template -->
                    <asp:PlaceHolder ID="phKycDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Customer Number</span><span class="detail-item-value"><asp:Literal ID="litKycCustNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Date of Birth</span><span class="detail-item-value"><asp:Literal ID="litKycDOB" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Email Address</span><span class="detail-item-value"><asp:Literal ID="litKycEmail" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Phone Number</span><span class="detail-item-value"><asp:Literal ID="litKycPhone" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Class Type</span><span class="detail-item-value"><asp:Literal ID="litKycType" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">KYC Status</span><span class="detail-item-value"><asp:Literal ID="litKycStatus" runat="server">Pending</asp:Literal></span></div>
                            
                            <div class="detail-item"><span class="detail-item-label">Application No</span><span class="detail-item-value"><asp:Literal ID="litKycAppNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Requested Account</span><span class="detail-item-value" style="color: var(--accent-primary);"><asp:Literal ID="litKycAccType" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Initial Deposit</span><span class="detail-item-value" style="color: var(--accent-success);"><asp:Literal ID="litKycDeposit" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Account Status</span><span class="detail-item-value"><asp:Literal ID="litKycAccStatus" runat="server">Pending</asp:Literal></span></div>
                        </div>
                        
                        <div style="background: rgba(255, 255, 255, 0.01); border: 1px solid rgba(255, 255, 255, 0.03); border-radius: 8px; padding: 1.25rem; margin-top: 1.25rem;">
                            <h4 style="font-size: 0.82rem; font-weight: 600; color: var(--text-primary); margin-bottom: 1rem;"><i class="fa-solid fa-file-shield" style="color:var(--accent-primary); margin-right:6px;"></i> Submitted KYC Registry Match Documents</h4>
                            <div class="details-grid" style="margin-top: 0;">
                                <div class="detail-item"><span class="detail-item-label">PAN Number</span><span class="detail-item-value" style="font-family: monospace;"><asp:Literal ID="litKycPan" runat="server">N/A</asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-item-label">Aadhaar Number</span><span class="detail-item-value" style="font-family: monospace;"><asp:Literal ID="litKycAadhaar" runat="server">N/A</asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-item-label">Driving Licence</span><span class="detail-item-value" style="font-family: monospace;"><asp:Literal ID="litKycDL" runat="server">N/A</asp:Literal></span></div>
                                <div class="detail-item"><span class="detail-item-label">Passport Number</span><span class="detail-item-value" style="font-family: monospace;"><asp:Literal ID="litKycPassport" runat="server">N/A</asp:Literal></span></div>
                            </div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Loan Details Template -->
                    <asp:PlaceHolder ID="phLoanDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Loan Amount Requested</span><span class="detail-item-value" style="color:var(--accent-success);"><asp:Literal ID="litLoanAmt" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Interest Rate</span><span class="detail-item-value"><asp:Literal ID="litLoanRate" runat="server">0.00%</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Tenure (Months)</span><span class="detail-item-value"><asp:Literal ID="litLoanTenure" runat="server">0</asp:Literal> Months</span></div>
                            <div class="detail-item"><span class="detail-item-label">Customer Number</span><span class="detail-item-value"><asp:Literal ID="litLoanCustNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Application Date</span><span class="detail-item-value"><asp:Literal ID="litLoanDate" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Processing Branch</span><span class="detail-item-value"><asp:Literal ID="litLoanBranch" runat="server">N/A</asp:Literal></span></div>
                        </div>
                        <div style="background: rgba(255, 255, 255, 0.01); border: 1px solid rgba(255, 255, 255, 0.03); border-radius: 8px; padding: 1rem; margin-top: 1rem;">
                            <h4 style="font-size: 0.82rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.5rem;"><i class="fa-solid fa-calculator" style="color:#a855f7; margin-right:6px;"></i> Financial Assessment Summary</h4>
                            <p style="font-size:0.78rem; color:var(--text-secondary); line-height:1.6; margin:0;">
                                Estimated Monthly Instalment (EMI): <strong>&#8377;<asp:Literal ID="litLoanEMI" runat="server">0.00</asp:Literal>/month</strong>.<br/>
                                Ensure applicant meets debt-to-income limits and checks background credit score criteria before approval.
                            </p>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Card Details Template -->
                    <asp:PlaceHolder ID="phCardDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Card Type Class</span><span class="detail-item-value"><asp:Literal ID="litCardClass" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Daily Limit Request</span><span class="detail-item-value"><asp:Literal ID="litCardLimit" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Linked Account ID</span><span class="detail-item-value"><asp:Literal ID="litCardAccNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Holder Printed Name</span><span class="detail-item-value"><asp:Literal ID="litCardHolder" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Masked Card Reference</span><span class="detail-item-value"><asp:Literal ID="litCardMasked" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Requested Date</span><span class="detail-item-value"><asp:Literal ID="litCardDate" runat="server">N/A</asp:Literal></span></div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Card Replacement Details Template -->
                    <asp:PlaceHolder ID="phReplaceDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Existing Card Number</span><span class="detail-item-value"><asp:Literal ID="litRepOldCard" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Replacement Reason</span><span class="detail-item-value" style="color:var(--accent-warning);"><asp:Literal ID="litRepReason" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Card Holder Name</span><span class="detail-item-value"><asp:Literal ID="litRepHolder" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Linked Account Number</span><span class="detail-item-value"><asp:Literal ID="litRepAcc" runat="server">N/A</asp:Literal></span></div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Card Unblock Details Template -->
                    <asp:PlaceHolder ID="phUnblockDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Blocked Card Number</span><span class="detail-item-value"><asp:Literal ID="litUnbCard" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Daily Limit</span><span class="detail-item-value"><asp:Literal ID="litUnbLimit" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Block Status Reason</span><span class="detail-item-value" style="color:var(--accent-danger);"><asp:Literal ID="litUnbReason" runat="server">Suspended / Temp Block</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Holder Name</span><span class="detail-item-value"><asp:Literal ID="litUnbHolder" runat="server">N/A</asp:Literal></span></div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Account Unfreeze Details Template -->
                    <asp:PlaceHolder ID="phUnfreezeDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Frozen Account No</span><span class="detail-item-value"><asp:Literal ID="litUnfAccNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Locked Balance</span><span class="detail-item-value" style="color:var(--accent-danger);"><asp:Literal ID="litUnfBalance" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Account Category</span><span class="detail-item-value"><asp:Literal ID="litUnfType" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Required Min Balance</span><span class="detail-item-value"><asp:Literal ID="litUnfMin" runat="server">&#8377;0.00</asp:Literal></span></div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Account Closure Details Template -->
                    <asp:PlaceHolder ID="phClosureDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Account to Close</span><span class="detail-item-value"><asp:Literal ID="litCloAccNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Current Balance</span><span class="detail-item-value"><asp:Literal ID="litCloBalance" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Linked Active Cards</span><span class="detail-item-value"><asp:Literal ID="litCloCards" runat="server">0</asp:Literal> Cards</span></div>
                            <div class="detail-item"><span class="detail-item-label">Account Category</span><span class="detail-item-value"><asp:Literal ID="litCloType" runat="server">N/A</asp:Literal></span></div>
                        </div>
                        <div style="background: rgba(239, 68, 68, 0.05); border: 1px solid rgba(239, 68, 68, 0.15); border-radius: 8px; padding: 1rem; margin-top: 1rem; font-size: 0.78rem; color: var(--text-secondary);">
                            <strong>Closure Criteria Check:</strong> Balance must be exactly <strong>&#8377;0.00</strong> to complete closure. Ensure all associated digital card assets are deactivated.
                        </div>
                    </asp:PlaceHolder>

                    <!-- Credit Facility Details Template -->
                    <asp:PlaceHolder ID="phCreditFacilityDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Requested Limit</span><span class="detail-item-value" style="color:var(--accent-success);"><asp:Literal ID="litFacLimit" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Employment Type</span><span class="detail-item-value"><asp:Literal ID="litFacEmployment" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Monthly Income</span><span class="detail-item-value" style="color:var(--accent-primary);"><asp:Literal ID="litFacIncome" runat="server">&#8377;0.00</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Source of Income</span><span class="detail-item-value"><asp:Literal ID="litFacSource" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Customer Number</span><span class="detail-item-value"><asp:Literal ID="litFacCustNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Purpose of Credit</span><span class="detail-item-value"><asp:Literal ID="litFacPurpose" runat="server">N/A</asp:Literal></span></div>
                        </div>
                    </asp:PlaceHolder>

                    <!-- Credit Card Details Template -->
                    <asp:PlaceHolder ID="phCreditCardDetails" runat="server" Visible="false">
                        <div class="details-grid">
                            <div class="detail-item"><span class="detail-item-label">Customer Number</span><span class="detail-item-value"><asp:Literal ID="litCcCustNo" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Credit Facility Reference ID</span><span class="detail-item-value">FAC-#<asp:Literal ID="litCcFacilityId" runat="server">N/A</asp:Literal></span></div>
                            <div class="detail-item"><span class="detail-item-label">Application Date</span><span class="detail-item-value"><asp:Literal ID="litCcDate" runat="server">N/A</asp:Literal></span></div>
                        </div>
                        <div style="background: rgba(251, 191, 36, 0.05); border: 1px solid rgba(251, 191, 36, 0.15); border-radius: 8px; padding: 1rem; margin-top: 1rem; font-size: 0.78rem; color: var(--text-secondary);">
                            <strong>Credit Facility Check:</strong> Approving this request will issue a new credit card contract linked to the customer's shared credit facility. No separate limit will be created.
                        </div>
                    </asp:PlaceHolder>

                    <!-- 6. Decision Panel -->
                    <div class="decision-actions-panel">
                        <div class="section-header" style="margin-top: 1rem;"><i class="fa-solid fa-sliders"></i> Administrative Decision Remarks</div>
                        <div class="input-group-custom">
                            <i class="fa-solid fa-pen-nib input-icon" style="top: 16px; transform: none;"></i>
                            <asp:TextBox ID="txtDecisionRemarks" runat="server" TextMode="MultiLine" Rows="3" CssClass="form-control-custom" placeholder="e.g. Identity verified / Loan credit checks passed..."></asp:TextBox>
                        </div>

                        <!-- Standard Decision Row (Non-KYC requests) -->
                        <asp:Panel ID="pnlStandardDecision" runat="server">
                            <div class="decision-buttons-row">
                                <asp:Button ID="btnApprove" runat="server" Text="Approve Request" CssClass="btn-decision btn-decision-approve" formnovalidate="formnovalidate" OnClick="btnApprove_Click" />
                                <asp:Button ID="btnReject" runat="server" Text="Reject Request" CssClass="btn-decision btn-decision-reject" formnovalidate="formnovalidate" OnClick="btnReject_Click" />
                            </div>
                        </asp:Panel>

                        <!-- KYC & Account Opening Multi-Stage Decision Row -->
                        <asp:Panel ID="pnlKycAccountDecision" runat="server" Visible="false">
                            <div style="background: rgba(255, 255, 255, 0.02); border: 1px solid var(--glass-border); padding: 1.25rem; border-radius: 12px; margin-top: 1.25rem;">
                                <h4 style="font-size: 0.9rem; font-weight: 600; color: var(--text-primary); margin-bottom: 0.75rem;"><i class="fa-solid fa-user-shield" style="color: var(--accent-primary); margin-right: 6px;"></i> Stage 1: KYC Decision</h4>
                                <asp:PlaceHolder ID="phKycActionPending" runat="server">
                                    <div class="decision-buttons-row" style="margin-top: 0.5rem; margin-bottom: 1rem;">
                                        <asp:Button ID="btnApproveKyc" runat="server" Text="Approve KYC" CssClass="btn-decision btn-decision-approve" formnovalidate="formnovalidate" OnClick="btnApproveKyc_Click" />
                                        <asp:Button ID="btnRejectKyc" runat="server" Text="Reject KYC" CssClass="btn-decision btn-decision-reject" formnovalidate="formnovalidate" OnClick="btnRejectKyc_Click" />
                                    </div>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder ID="phKycActionCompleted" runat="server" Visible="false">
                                    <div style="font-size: 0.95rem; font-weight: 600; margin-bottom: 1rem;">
                                        KYC Status: <asp:Label ID="lblKycStatusBadge" runat="server" Text="APPROVED" Style="color: var(--accent-success); font-weight: 700;"></asp:Label>
                                    </div>
                                </asp:PlaceHolder>

                                <h4 style="font-size: 0.9rem; font-weight: 600; color: var(--text-primary); margin-top: 1rem; margin-bottom: 0.75rem;"><i class="fa-solid fa-file-invoice-dollar" style="color: var(--accent-primary); margin-right: 6px;"></i> Stage 2: Account Opening Approval</h4>
                                <asp:PlaceHolder ID="phAccountActionLocked" runat="server">
                                    <p style="font-size: 0.8rem; color: var(--text-muted); line-height: 1.5; margin: 0.25rem 0;">
                                        <i class="fa-solid fa-lock" style="margin-right: 4px;"></i> KYC verification must be completed before the account can be approved.
                                    </p>
                                    <div class="decision-buttons-row" style="margin-top: 0.5rem; opacity: 0.4;">
                                        <asp:Button ID="btnApproveAccountDisabled" runat="server" Text="Approve Account" Enabled="false" CssClass="btn-decision" style="cursor: not-allowed;" />
                                    </div>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder ID="phAccountActionEligible" runat="server" Visible="false">
                                    <div class="decision-buttons-row" style="margin-top: 0.5rem;">
                                        <asp:Button ID="btnApproveAccount" runat="server" Text="Approve Account" CssClass="btn-decision btn-decision-approve" formnovalidate="formnovalidate" OnClick="btnApproveAccount_Click" />
                                        <asp:Button ID="btnRejectAccount" runat="server" Text="Reject Account" CssClass="btn-decision btn-decision-reject" formnovalidate="formnovalidate" OnClick="btnRejectAccount_Click" />
                                    </div>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder ID="phAccountActionCompleted" runat="server" Visible="false">
                                    <div style="font-size: 0.95rem; font-weight: 600; margin-top: 0.5rem;">
                                        Account Status: <asp:Label ID="lblAccountStatusBadge" runat="server" Text="APPROVED" Style="color: var(--accent-success); font-weight: 700;"></asp:Label>
                                    </div>
                                </asp:PlaceHolder>
                            </div>
                        </asp:Panel>
                    </div>
                </asp:PlaceHolder>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
