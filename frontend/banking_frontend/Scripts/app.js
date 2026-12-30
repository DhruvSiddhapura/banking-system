/**
 * Banking System - Global Client Scripts
 */

// --- GLOBAL LOADER HANDLERS ---
function showGlobalLoader() {
    var loader = document.getElementById('loader-overlay');
    if (loader) {
        loader.classList.remove('fade-out');
    }
}

function hideGlobalLoader() {
    var loader = document.getElementById('loader-overlay');
    if (loader) {
        loader.classList.add('fade-out');
    }
}

// Fade out loader on page load
window.addEventListener('load', function () {
    setTimeout(hideGlobalLoader, 300); // Small timeout for visual smooth transition
});

// Intercept form submissions to show loader
document.addEventListener('submit', function (e) {
    var submitter = e.submitter || document.activeElement;
    var targetEl = document.querySelector('[name="__EVENTTARGET"]');
    var target = targetEl ? targetEl.value : '';

    var isNoLoader = false;
    if (submitter) {
        if (submitter.getAttribute('data-no-loader') === 'true' || 
            submitter.classList.contains('no-loader') || 
            (submitter.closest && submitter.closest('.no-loader, [data-no-loader="true"]'))) {
            isNoLoader = true;
        }
        if (submitter.id && (
            submitter.id.indexOf('btnShowOpenAccountModal') !== -1 || 
            submitter.id.indexOf('btnOpenNewAccount') !== -1 || 
            submitter.id.indexOf('btnCloseOpenAccountModal') !== -1 || 
            submitter.id.indexOf('btnCancelOpenAccount') !== -1 || 
            submitter.id.indexOf('btnOpenNomineeModal') !== -1 || 
            submitter.id.indexOf('btnCloseNomineeModal') !== -1 || 
            submitter.id.indexOf('btnCancelNominee') !== -1 || 
            submitter.id.indexOf('btnSubmitNominee') !== -1 || 
            submitter.id.indexOf('btnOpenAddModal') !== -1 || 
            submitter.id.indexOf('btnCloseAddModal') !== -1 || 
            submitter.id.indexOf('btnVerifyAccount') !== -1 || 
            submitter.id.indexOf('txtAddIFSC') !== -1 || 
            submitter.id.indexOf('btnUpdatePassword') !== -1 || 
            submitter.id.indexOf('btnUpdatePin') !== -1 ||
            submitter.id.indexOf('txtOldPin') !== -1 || 
            submitter.id.indexOf('txtNewPin') !== -1 || 
            submitter.id.indexOf('txtConfirmPin') !== -1 ||
            submitter.id.indexOf('btnApplyFilters') !== -1 ||
            submitter.id.indexOf('btnClearFilters') !== -1 ||
            submitter.id.indexOf('btnDownloadStatement') !== -1 ||
            submitter.id.indexOf('btnGenerateStatement') !== -1
        )) {
            isNoLoader = true;
        }
    }
    if (target && (
        target.indexOf('btnShowOpenAccountModal') !== -1 || 
        target.indexOf('btnOpenNewAccount') !== -1 || 
        target.indexOf('btnCloseOpenAccountModal') !== -1 || 
        target.indexOf('btnCancelOpenAccount') !== -1 || 
        target.indexOf('btnOpenNomineeModal') !== -1 || 
        target.indexOf('btnCloseNomineeModal') !== -1 || 
        target.indexOf('btnCancelNominee') !== -1 || 
        target.indexOf('btnSubmitNominee') !== -1 ||
        target.indexOf('btnApplyFilters') !== -1 ||
        target.indexOf('btnClearFilters') !== -1 ||
        target.indexOf('btnDownloadStatement') !== -1 ||
        target.indexOf('btnGenerateStatement') !== -1
    )) {
        isNoLoader = true;
    }

    if (isNoLoader) {
        return;
    }

    // If the event wasn't prevented, show the loading screen
    if (!e.defaultPrevented) {
        showGlobalLoader();
    }
});

// Hook ASP.NET AJAX lifecycle
document.addEventListener('DOMContentLoaded', function () {
    if (typeof Sys !== 'undefined' && typeof Sys.WebForms !== 'undefined') {
        var prm = Sys.WebForms.PageRequestManager.getInstance();
        prm.add_beginRequest(function (sender, args) {
            var el = args ? args.get_postBackElement() : null;
            var isNoLoader = false;
            if (el) {
                if (el.getAttribute('data-no-loader') === 'true' || 
                    el.classList.contains('no-loader') || 
                    (el.closest && el.closest('.no-loader, [data-no-loader="true"]'))) {
                    isNoLoader = true;
                }
                if (el.id && (
                    el.id.indexOf('btnShowOpenAccountModal') !== -1 || 
                    el.id.indexOf('btnOpenNewAccount') !== -1 || 
                    el.id.indexOf('btnCloseOpenAccountModal') !== -1 || 
                    el.id.indexOf('btnCancelOpenAccount') !== -1 || 
                    el.id.indexOf('btnOpenNomineeModal') !== -1 || 
                    el.id.indexOf('btnCloseNomineeModal') !== -1 || 
                    el.id.indexOf('btnCancelNominee') !== -1 || 
                    el.id.indexOf('btnSubmitNominee') !== -1 || 
                    el.id.indexOf('btnOpenAddModal') !== -1 || 
                    el.id.indexOf('btnCloseAddModal') !== -1 || 
                    el.id.indexOf('btnVerifyAccount') !== -1 || 
                    el.id.indexOf('txtAddIFSC') !== -1 || 
                    el.id.indexOf('btnUpdatePassword') !== -1 || 
                    el.id.indexOf('btnUpdatePin') !== -1 ||
                    el.id.indexOf('btnApplyFilters') !== -1 ||
                    el.id.indexOf('btnClearFilters') !== -1 ||
                    el.id.indexOf('btnDownloadStatement') !== -1 ||
                    el.id.indexOf('btnGenerateStatement') !== -1
                )) {
                    isNoLoader = true;
                }
            }
            if (isNoLoader) {
                return;
            }
            showGlobalLoader();
        });
        prm.add_endRequest(function () {
            hideGlobalLoader();
        });
    }

    // --- PROFILE DROPDOWN MENU TOGGLE ---
    var profileBtn = document.getElementById('profileBtn');
    var profileMenu = document.getElementById('profileMenu');

    if (profileBtn && profileMenu) {
        profileBtn.addEventListener('click', function (e) {
            e.stopPropagation();
            profileMenu.classList.toggle('show');
        });

        document.addEventListener('click', function (e) {
            if (!profileMenu.contains(e.target) && e.target !== profileBtn) {
                profileMenu.classList.remove('show');
            }
        });
    }

    // --- MOBILE SIDEBAR TOGGLE ---
    var sidebar = document.querySelector('.sidebar');
    var headerLeft = document.querySelector('.brand-section');
    
    if (sidebar && headerLeft && !headerLeft.querySelector('.mobile-menu-btn')) {
        var toggleBtn = document.createElement('button');
        toggleBtn.type = 'button';
        toggleBtn.className = 'notification-trigger mobile-menu-btn';
        toggleBtn.innerHTML = '<i class="fa-solid fa-bars"></i>';
        toggleBtn.style.marginRight = '10px';
        toggleBtn.style.border = 'none';
        toggleBtn.style.background = 'transparent';
        toggleBtn.style.color = 'var(--text-secondary)';
        toggleBtn.style.cursor = 'pointer';

        headerLeft.insertBefore(toggleBtn, headerLeft.firstChild);

        toggleBtn.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            sidebar.classList.toggle('open');
        });

        document.addEventListener('click', function (e) {
            if (sidebar.classList.contains('open') && !sidebar.contains(e.target) && e.target !== toggleBtn) {
                sidebar.classList.remove('open');
            }
        });
    }

    // --- SESSION INACTIVITY TIMER ---
    startSessionTimer();
});

// --- SESSION TOAST NOTIFICATION ---
function showSessionToast(message, type, title) {
    // Inject styles once into the document head
    if (!document.getElementById('apex-toast-styles')) {
        var style = document.createElement('style');
        style.id = 'apex-toast-styles';
        style.textContent = [
            '#apex-toast-container{position:fixed;bottom:24px;right:24px;z-index:99999;display:flex;flex-direction:column;gap:10px;pointer-events:none;}',
            '.apex-toast{display:flex;align-items:flex-start;gap:12px;padding:14px 16px;border-radius:12px;background:var(--bg-secondary,#0c0c0e);border:1px solid var(--glass-border,rgba(255,255,255,0.08));box-shadow:0 24px 48px rgba(0,0,0,0.5),0 0 0 1px rgba(255,255,255,0.04);min-width:280px;max-width:370px;pointer-events:all;position:relative;overflow:hidden;transform:translateX(calc(100% + 32px));opacity:0;transition:transform 0.4s cubic-bezier(0.34,1.56,0.64,1),opacity 0.3s ease;font-family:var(--font-sans,"Inter",sans-serif);}',
            '.apex-toast.apex-toast-show{transform:translateX(0);opacity:1;}',
            '.apex-toast.apex-toast-hide{transform:translateX(calc(100% + 32px));opacity:0;transition:transform 0.35s ease,opacity 0.35s ease;}',
            '.apex-toast-icon{width:34px;height:34px;border-radius:8px;display:flex;align-items:center;justify-content:center;flex-shrink:0;font-size:14px;}',
            '.apex-toast-warning .apex-toast-icon{background:rgba(245,158,11,0.15);color:#f59e0b;}',
            '.apex-toast-error .apex-toast-icon{background:rgba(220,38,38,0.15);color:#dc2626;}',
            '.apex-toast-info .apex-toast-icon{background:rgba(37,99,235,0.15);color:#2563eb;}',
            '.apex-toast-body{flex:1;min-width:0;}',
            '.apex-toast-title{font-size:0.82rem;font-weight:600;color:var(--text-primary,#f5f5f7);margin-bottom:3px;letter-spacing:-0.01em;}',
            '.apex-toast-msg{font-size:0.76rem;color:var(--text-secondary,#a1a1aa);line-height:1.5;}',
            '.apex-toast-bar{position:absolute;bottom:0;left:0;height:2px;width:100%;transform-origin:left;animation:apexToastBar 2.5s linear forwards;}',
            '.apex-toast-warning .apex-toast-bar{background:#f59e0b;}',
            '.apex-toast-error .apex-toast-bar{background:#dc2626;}',
            '.apex-toast-info .apex-toast-bar{background:#2563eb;}',
            '@keyframes apexToastBar{from{transform:scaleX(1);}to{transform:scaleX(0);}}'
        ].join('');
        document.head.appendChild(style);
    }

    // Get or create toast container
    var container = document.getElementById('apex-toast-container');
    if (!container) {
        container = document.createElement('div');
        container.id = 'apex-toast-container';
        document.body.appendChild(container);
    }

    var icons = { warning: 'fa-triangle-exclamation', error: 'fa-circle-xmark', info: 'fa-circle-info' };
    var icon = icons[type] || 'fa-circle-info';
    var toastTitle = title || (type === 'warning' ? 'Session Warning' : type === 'error' ? 'Session Expired' : 'Notice');

    var toast = document.createElement('div');
    toast.className = 'apex-toast apex-toast-' + (type || 'info');
    toast.innerHTML =
        '<div class="apex-toast-icon"><i class="fa-solid ' + icon + '"></i></div>' +
        '<div class="apex-toast-body">' +
            '<div class="apex-toast-title">' + toastTitle + '</div>' +
            '<div class="apex-toast-msg">' + message + '</div>' +
        '</div>' +
        '<div class="apex-toast-bar"></div>';

    container.appendChild(toast);

    // Trigger slide-in animation (double RAF ensures transition fires)
    requestAnimationFrame(function() {
        requestAnimationFrame(function() {
            toast.classList.add('apex-toast-show');
        });
    });

    // Auto-dismiss (synced with 2.5s redirect delay)
    setTimeout(function() {
        toast.classList.remove('apex-toast-show');
        toast.classList.add('apex-toast-hide');
        setTimeout(function() {
            if (toast.parentNode) toast.parentNode.removeChild(toast);
        }, 400);
    }, 2500);
}

// --- SESSION TIMER ---
function startSessionTimer() {
    var timerDisplay = document.getElementById('sessionTimer');
    if (!timerDisplay) return;

    // 1. Inactivity tracking
    var lastActivityTime = Date.now();

    function resetInactivity() {
        lastActivityTime = Date.now();
    }

    // Register UI activity listeners
    window.addEventListener('mousemove', resetInactivity);
    window.addEventListener('mousedown', resetInactivity);
    window.addEventListener('keypress', resetInactivity);
    window.addEventListener('scroll', resetInactivity);
    window.addEventListener('touchstart', resetInactivity);

    // 2. JWT expiration tracking (display only — actual refresh handled server-side on next navigation)
    var storedTime = sessionStorage.getItem('token_remaining_seconds');
    var setAt = sessionStorage.getItem('token_timer_set_at');
    var jwtRemainingSeconds = 900; // default 15 minutes

    if (storedTime && setAt) {
        var elapsed = Math.floor((Date.now() - parseInt(setAt)) / 1000);
        jwtRemainingSeconds = parseInt(storedTime) - elapsed;
    }

    if (jwtRemainingSeconds < 0) {
        jwtRemainingSeconds = 0;
    }

    var jwtSetAt = Date.now();

    function updateDisplay() {
        var now = Date.now();

        // 1. Check Inactivity Timeout (2 minutes = 120 seconds)
        var inactiveElapsed = Math.floor((now - lastActivityTime) / 1000);
        if (inactiveElapsed >= 120) {
            clearInterval(interval);
            timerDisplay.textContent = "00:00";
            sessionStorage.removeItem('token_remaining_seconds');
            sessionStorage.removeItem('token_timer_set_at');
            showSessionToast(
                "You've been inactive. Redirecting to login...",
                "warning",
                "Inactivity Timeout"
            );
            setTimeout(function() {
                window.location.href = (window.appRootPath || "/") + "Pages/Auth/Login.aspx?reason=timeout";
            }, 2500);
            return;
        }

        // 2. Calculate JWT Token Time Remaining
        //    When the token expires, the server will transparently refresh it on the next
        //    page navigation — the user stays on their requested page without any redirect.
        var jwtElapsed = Math.floor((now - jwtSetAt) / 1000);
        var currentJwtRemaining = jwtRemainingSeconds - jwtElapsed;

        // 3. Update the visual timer badge in the header (clamp to 00:00, no redirect)
        var displayTime = Math.max(0, currentJwtRemaining);
        var minutes = Math.floor(displayTime / 60);
        var seconds = displayTime % 60;

        minutes = minutes < 10 ? '0' + minutes : minutes;
        seconds = seconds < 10 ? '0' + seconds : seconds;

        timerDisplay.textContent = minutes + ":" + seconds;

        // 4. Save current JWT parameters to sessionStorage for cross-page persistence
        sessionStorage.setItem('token_remaining_seconds', currentJwtRemaining);
        sessionStorage.setItem('token_timer_set_at', now);
    }

    updateDisplay();
    var interval = setInterval(updateDisplay, 1000);
}

// --- CUSTOM DROPDOWN SELECTOR INIT LOGIC ---
function initCustomDropdown(clientIdOrElement) {
    var wrapper = typeof clientIdOrElement === 'string'
        ? (document.getElementById(clientIdOrElement + "_wrapper") || document.getElementById(clientIdOrElement))
        : clientIdOrElement;

    if (!wrapper) return;

    var select = wrapper.querySelector("select");
    var trigger = wrapper.querySelector(".custom-select-trigger");
    var optionsList = wrapper.querySelector(".custom-select-options-list");
    if (!trigger || !optionsList) return;

    var textSpan = trigger.querySelector(".custom-select-text");

    if (!select) return;

    // Clear and populate custom options from hidden select tag
    optionsList.innerHTML = "";
    var selectedOptionText = null;

    Array.from(select.options).forEach(function (option) {
        var optDiv = document.createElement("div");
        optDiv.className = "custom-select-option-item";
        optDiv.textContent = option.text;
        optDiv.setAttribute("data-value", option.value);
        if (option.selected) {
            optDiv.classList.add("selected");
            selectedOptionText = option.text;
        }

        optDiv.addEventListener("click", function (e) {
            e.stopPropagation();
            select.value = option.value;
            if (textSpan) textSpan.textContent = option.text;

            // Toggle selected class
            optionsList.querySelectorAll(".custom-select-option-item").forEach(function (item) {
                item.classList.remove("selected");
            });
            optDiv.classList.add("selected");

            // Close dropdown
            wrapper.classList.remove("open");

            // Trigger change event
            var event = new Event('change', { bubbles: true });
            select.dispatchEvent(event);

            if (select.getAttribute("onchange") || select.onchange) {
                if (typeof __doPostBack === 'function') {
                    __doPostBack(select.name, '');
                } else if (typeof select.onchange === 'function') {
                    select.onchange();
                }
            }
        });

        optionsList.appendChild(optDiv);
    });

    if (textSpan) {
        if (selectedOptionText) {
            textSpan.textContent = selectedOptionText;
        } else if (select.options.length > 0 && select.selectedIndex >= 0) {
            textSpan.textContent = select.options[select.selectedIndex].text;
        } else if (select.options.length > 0) {
            textSpan.textContent = select.options[0].text;
        } else {
            textSpan.textContent = "Select option...";
        }
    }

    if (!trigger._customDropdownBound) {
        trigger._customDropdownBound = true;
        trigger.addEventListener("click", function (e) {
            e.stopPropagation();

            if (select.options.length !== optionsList.children.length) {
                initCustomDropdown(wrapper);
            }

            var wasOpen = wrapper.classList.contains("open");

            // Close all other open custom dropdowns
            document.querySelectorAll(".custom-select-wrapper.open").forEach(function (w) {
                if (w !== wrapper) w.classList.remove("open");
            });

            if (!wasOpen) {
                wrapper.classList.add("open");
            } else {
                wrapper.classList.remove("open");
            }
        });
    }
}

function initAllCustomDropdowns() {
    var wrappers = document.querySelectorAll(".custom-select-wrapper");
    wrappers.forEach(function (wrapper) {
        initCustomDropdown(wrapper);
    });
}

// Global delegated click handler for robust opening & outside-click closing
document.addEventListener("click", function (e) {
    var trigger = e.target.closest(".custom-select-trigger");
    if (trigger) {
        var wrapper = trigger.closest(".custom-select-wrapper");
        if (wrapper) {
            e.stopPropagation();
            var optionsList = wrapper.querySelector(".custom-select-options-list");
            var select = wrapper.querySelector("select");
            if (!trigger._customDropdownBound || (select && select.options.length > 0 && (!optionsList || optionsList.children.length === 0))) {
                initCustomDropdown(wrapper);
            }
            var wasOpen = wrapper.classList.contains("open");
            document.querySelectorAll(".custom-select-wrapper.open").forEach(function (w) {
                if (w !== wrapper) w.classList.remove("open");
            });
            if (!wasOpen) {
                wrapper.classList.add("open");
            } else {
                wrapper.classList.remove("open");
            }
            return;
        }
    }

    if (!e.target.closest(".custom-select-wrapper")) {
        document.querySelectorAll(".custom-select-wrapper.open").forEach(function (w) {
            w.classList.remove("open");
        });
    }
});

// Auto-run on DOM ready
document.addEventListener("DOMContentLoaded", function () {
    initAllCustomDropdowns();
});

// Auto-run on ASP.NET AJAX partial postbacks (UpdatePanels)
function bindDropdownPageRequestManager() {
    if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        var prm = Sys.WebForms.PageRequestManager.getInstance();
        if (!prm._dropdownInitialized) {
            prm._dropdownInitialized = true;
            prm.add_pageLoaded(function () {
                initAllCustomDropdowns();
            });
            prm.add_endRequest(function () {
                initAllCustomDropdowns();
            });
        }
    }
}

if (document.readyState === "complete" || document.readyState === "interactive") {
    bindDropdownPageRequestManager();
} else {
    document.addEventListener("DOMContentLoaded", bindDropdownPageRequestManager);
}

// --- GLOBAL HOLD-TO-REVEAL HANDLERS ---
function findRevealButton(el) {
    while (el && el !== document) {
        if (el.classList && el.classList.contains('btn-reveal-hold')) {
            return el;
        }
        el = el.parentElement;
    }
    return null;
}

function getRevealTarget(btn) {
    if (!btn) return null;
    var targetId = btn.getAttribute('data-target');
    if (targetId) {
        var el = document.getElementById(targetId);
        if (el) return el;
    }
    var parent = btn.parentElement;
    if (parent) {
        var sibling = parent.querySelector('.maskable-number');
        if (sibling) return sibling;
    }
    return null;
}

function revealMaskedText(btn) {
    var target = getRevealTarget(btn);
    var unmasked = btn.getAttribute('data-unmasked');
    if (target && unmasked) {
        target.innerText = unmasked;
    }
}

function restoreMaskedText(btn) {
    var target = getRevealTarget(btn);
    var masked = btn.getAttribute('data-masked');
    if (target && masked) {
        target.innerText = masked;
    }
}

function maskAllRevealButtons() {
    var btns = document.querySelectorAll('.btn-reveal-hold');
    btns.forEach(function (b) { restoreMaskedText(b); });
}

window.addEventListener('mouseup', maskAllRevealButtons);
window.addEventListener('touchend', maskAllRevealButtons);
window.addEventListener('touchcancel', maskAllRevealButtons);

document.addEventListener('mousedown', function (e) {
    var btn = findRevealButton(e.target);
    if (btn) {
        e.preventDefault();
        revealMaskedText(btn);
    }
});

document.addEventListener('mouseup', function (e) {
    var btn = findRevealButton(e.target);
    if (btn) {
        restoreMaskedText(btn);
    }
});

document.addEventListener('mouseleave', function (e) {
    var btn = findRevealButton(e.target);
    if (btn) {
        restoreMaskedText(btn);
    } else {
        maskAllRevealButtons();
    }
}, true);

document.addEventListener('touchstart', function (e) {
    var btn = findRevealButton(e.target);
    if (btn) {
        e.preventDefault();
        revealMaskedText(btn);
    }
}, { passive: false });

document.addEventListener('keydown', function (e) {
    if (e.key === ' ' || e.key === 'Enter') {
        var btn = findRevealButton(e.target);
        if (btn) {
            e.preventDefault();
            revealMaskedText(btn);
        }
    }
});

document.addEventListener('keyup', function (e) {
    if (e.key === ' ' || e.key === 'Enter') {
        var btn = findRevealButton(e.target);
        if (btn) {
            restoreMaskedText(btn);
        }
    }
});

document.addEventListener('contextmenu', function (e) {
    var btn = findRevealButton(e.target);
    if (btn) {
        e.preventDefault();
        restoreMaskedText(btn);
    }
});

// --- GLOBAL PORTAL THEME HANDLER ---
function setPortalTheme(theme) {
    localStorage.setItem("theme", theme);
    document.documentElement.setAttribute("data-theme", theme);

    // Toggle active classes
    document.querySelectorAll(".theme-select-btn").forEach(function (btn) {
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

function initPortalTheme() {
    var theme = localStorage.getItem("theme") || "dark";
    document.documentElement.setAttribute("data-theme", theme);
    if (theme === 'dark') {
        var darkBtn = document.querySelector(".dark-theme-btn");
        if (darkBtn) darkBtn.classList.add("active");
    } else {
        var lightBtn = document.querySelector(".light-theme-btn");
        if (lightBtn) lightBtn.classList.add("active");
    }
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initPortalTheme);
} else {
    initPortalTheme();
}

if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
    Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
        initPortalTheme();
    });
}


