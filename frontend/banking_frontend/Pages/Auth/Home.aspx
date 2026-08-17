<%@ Page Title="Modern Digital Banking" Language="C#" MasterPageFile="~/Layouts/Site.Master" AutoEventWireup="true" CodeBehind="Home.aspx.cs" Inherits="banking_frontend.Auth.Home" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="<%= ResolveUrl("~/Content/Auth/Home.css") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <!-- Navbar Component -->
    <nav class="landing-nav" id="mainNav">
        <a href="Home.aspx" class="brand-logo-container">
            <div class="brand-icon-wrapper">
                <i class="fa-solid fa-building-columns"></i>
            </div>
            <span class="brand-name">APEX TRUST</span>
        </a>
        <ul class="nav-links">
            <li><a href="#features" class="nav-link-item">Features</a></li>
            <li><a href="#rates" class="nav-link-item">Rates</a></li>
            <li><a href="#security" class="nav-link-item">Security</a></li>
        </ul>
        <div class="nav-ctas">
            <a href="Login.aspx" class="btn-nav-login">Sign In</a>
            <a href="Register.aspx" class="btn-nav-action">Open Account</a>
        </div>
    </nav>

    <!-- Hero Showcase Section -->
    <section class="hero-section">
        <div class="hero-info">
            <div class="hero-tag">
                <i class="fa-solid fa-lock-open" style="margin-right: 6px;"></i> Next-Gen Capital Security
            </div>
            <h1 class="hero-title">The Future of Digital Banking is Here</h1>
            <p class="hero-desc">Experience secure, high-yield, and real-time banking built on advanced cryptographic security, transparent rates, and state-of-the-art interface systems.</p>
            <div class="hero-buttons">
                <a href="Register.aspx" class="btn-hero-primary">Create Account</a>
                <a href="#features" class="btn-hero-secondary">Explore Features</a>
            </div>
        </div>
        <div class="hero-visuals">
            <!-- credit card floating graphic representation -->
            <div class="glass-card-mockup">
                <div style="display: flex; justify-content: space-between; align-items: center;">
                    <div class="mockup-chip"></div>
                    <div class="mockup-logo">
                        <i class="fa-solid fa-shield-halved" style="color: var(--accent-primary);"></i>
                        <span style="font-size: 0.95rem; font-weight: 700; color: #fff; letter-spacing: 0.5px;">APEX</span>
                    </div>
                </div>
                <div class="mockup-number">xxxx xxxx xxxx 9548</div>
                <div class="mockup-footer">
                    <div>
                        <span style="display: block; font-size: 0.55rem; opacity: 0.7;">Card Holder</span>
                        <span class="mockup-name">VALUED CUSTOMER</span>
                    </div>
                    <div style="text-align: right;">
                        <span style="display: block; font-size: 0.55rem; opacity: 0.7;">Expires</span>
                        <span style="color: #fff; font-weight: 600; font-size: 0.85rem;">12/29</span>
                    </div>
                </div>
            </div>

            <!-- floating metadata statistics indicator panel -->
            <div class="floating-accent-panel">
                <div class="panel-stat-row">
                    <div class="panel-stat-icon">
                        <i class="fa-solid fa-arrow-trend-up"></i>
                    </div>
                    <div class="panel-stat-details">
                        <h5>+7.80% APY</h5>
                        <p>Fixed Deposit Yield Rate</p>
                    </div>
                </div>
                <div class="panel-stat-row">
                    <div class="panel-stat-icon" style="background: rgba(37, 99, 235, 0.1); color: var(--accent-primary);">
                        <i class="fa-solid fa-shield-halved"></i>
                    </div>
                    <div class="panel-stat-details">
                        <h5>Multi-Layer Auth</h5>
                        <p>256-Bit Hardware Encrypted</p>
                    </div>
                </div>
            </div>
        </div>
    </section>

    <!-- Key Core Features Grid -->
    <section class="section-wrapper" id="features">
        <div class="section-header">
            <span class="section-tagline">Engineered for Excellence</span>
            <h2 class="section-title">Smart Banking Architecture</h2>
            <p class="section-subtitle">Ditch traditional constraints. Experience lightning-fast transactions backed by the industry's most robust technical infrastructures.</p>
        </div>

        <div class="features-grid">
            <div class="feature-card">
                <div class="feature-icon-wrapper">
                    <i class="fa-solid fa-bolt"></i>
                </div>
                <h3>Real-Time Transfers</h3>
                <p>Execute peer-to-peer and global wire transfers with sub-second confirmation protocols and instant validation checks.</p>
            </div>

            <div class="feature-card">
                <div class="feature-icon-wrapper">
                    <i class="fa-solid fa-vault"></i>
                </div>
                <h3>Advanced Protection</h3>
                <p>Every account is fortified with multi-factor session timers, biometric handshake verification, and immediate transaction locks.</p>
            </div>

            <div class="feature-card">
                <div class="feature-icon-wrapper">
                    <i class="fa-solid fa-chart-line"></i>
                </div>
                <h3>Fixed Term Deposits</h3>
                <p>Lock in guaranteed high-yield rates with flexible maturity tenures spanning 1 to 5 years, paying out interest directly to your balance.</p>
            </div>

            <div class="feature-card">
                <div class="feature-icon-wrapper">
                    <i class="fa-solid fa-credit-card"></i>
                </div>
                <h3>Virtual Card Controls</h3>
                <p>Instantly deploy, restrict, freeze, or delete virtual debit cards directly from your customer dashboard for secure online checkouts.</p>
            </div>
        </div>
    </section>

    <!-- Interest Yield Rates Showcase Table -->
    <section class="section-wrapper" id="rates">
        <div class="section-header">
            <span class="section-tagline">Maximize Capital Yields</span>
            <h2 class="section-title">Transparent Interest Offerings</h2>
            <p class="section-subtitle">We offer competitive interest rates across standard accounts and fixed deposit certificates without hidden maintenance fees.</p>
        </div>

        <div class="rates-container">
            <table class="rates-table">
                <thead>
                    <tr>
                        <th>Account Tier & Type</th>
                        <th>Minimum Balance</th>
                        <th>APY Interest Rate</th>
                        <th>Standard Benefits</th>
                    </tr>
                </thead>
                <tbody>
                    <tr>
                        <td><strong>Classic Savings</strong></td>
                        <td>&#8377;0.00</td>
                        <td><span class="rate-badge">2.40% APY</span></td>
                        <td>Zero monthly fees, free virtual card, standard support.</td>
                    </tr>
                    <tr>
                        <td><strong>Premium Checking</strong></td>
                        <td>&#8377;1,000.00</td>
                        <td><span class="rate-badge">3.80% APY</span></td>
                        <td>Priority wire transfer routing, higher daily card limits.</td>
                    </tr>
                    <tr>
                        <td><strong>Apex Signature Gold</strong></td>
                        <td>&#8377;10,000.00</td>
                        <td><span class="rate-badge">5.20% APY</span></td>
                        <td>Dedicated account manager, zero fee currency exchange.</td>
                    </tr>
                    <tr>
                        <td><strong>Fixed-Term Certificates (FD)</strong></td>
                        <td>&#8377;5,000.00</td>
                        <td><span class="rate-badge" style="background: rgba(99,102,241,0.15); color: var(--accent-primary);">7.80% APY</span></td>
                        <td>Guaranteed return rates, auto-renewal options, periodic payouts.</td>
                    </tr>
                </tbody>
            </table>
        </div>
    </section>

    <!-- Trust Stats & Gating Section -->
    <section class="section-wrapper" id="security" style="background: radial-gradient(circle at bottom, rgba(37, 99, 235, 0.05), transparent 70%);">
        <div class="section-header">
            <span class="section-tagline">Rest Easy with ApexGuard</span>
            <h2 class="section-title">Institutional Grade Trust</h2>
            <p class="section-subtitle">Your capital is shielded by sovereign-level security protocols and insurance programs.</p>
        </div>

        <div class="trust-metrics">
            <div class="trust-item">
                <div class="trust-num">99.99%</div>
                <div class="trust-label">System Uptime</div>
            </div>
            <div class="trust-item">
                <div class="trust-num">256-Bit</div>
                <div class="trust-label">Hardware Encryption</div>
            </div>
            <div class="trust-item">
                <div class="trust-num">&#8377;5 Lakhs</div>
                <div class="trust-label">DICGC Insurance Coverage</div>
            </div>
        </div>
    </section>

    <!-- Bottom Call-To-Action Banner -->
    <section class="cta-banner">
        <h2>Ready to optimize your capital?</h2>
        <p>Sign up in under 3 minutes, link your external accounts securely, and start earning interest instantly.</p>
        <a href="Register.aspx" class="btn-hero-primary" style="padding: 1.1rem 3rem; font-size: 1.1rem;">Open An Account Now</a>
    </section>

    <!-- Public Footer -->
    <footer class="landing-footer">
        <div class="footer-grid">
            <div class="footer-brand">
                <h4>APEX TRUST</h4>
                <p>Sovereign-grade digital banking. Engineered with cryptographic security protocols and transparent yield products.</p>
            </div>
            <div class="footer-column">
                <h5>Products</h5>
                <ul class="footer-links">
                    <li><a href="#rates">Savings Accounts</a></li>
                    <li><a href="#rates">Checking Accounts</a></li>
                    <li><a href="#rates">Fixed Deposits</a></li>
                    <li><a href="#features">Virtual Debit Cards</a></li>
                </ul>
            </div>
            <div class="footer-column">
                <h5>Security</h5>
                <ul class="footer-links">
                    <li><a href="#security">Encryption Keys</a></li>
                    <li><a href="#security">FDIC Coverage</a></li>
                    <li><a href="#security">Fraud Protection</a></li>
                </ul>
            </div>
            <div class="footer-column">
                <h5>Company</h5>
                <ul class="footer-links">
                    <li><a href="#">About Us</a></li>
                    <li><a href="#">Careers</a></li>
                    <li><a href="#">Press Kit</a></li>
                </ul>
            </div>
        </div>
        <div class="footer-bottom">
            <p>&copy; 2026 Apex Trust Bank. All rights reserved. Registered financial institution.</p>
            <div style="display: flex; gap: 1.5rem;">
                <a href="#" class="nav-link-item" style="font-size: 0.8rem;">Privacy Policy</a>
                <a href="#" class="nav-link-item" style="font-size: 0.8rem;">Terms of Service</a>
            </div>
        </div>
    </footer>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="FooterScripts" runat="server">
    <script type="text/javascript">
        // Dynamic scroll header animation
        window.addEventListener('scroll', function() {
            var nav = document.getElementById('mainNav');
            if (window.scrollY > 50) {
                nav.classList.add('scrolled');
            } else {
                nav.classList.remove('scrolled');
            }
        });
    </script>
</asp:Content>
