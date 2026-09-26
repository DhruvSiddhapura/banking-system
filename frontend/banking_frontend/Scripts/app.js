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
    
    if (sidebar && headerLeft) {
        // Can add mobile menu icon toggle dynamically if mobile sizing matches
        var toggleBtn = document.createElement('button');
        toggleBtn.className = 'notification-trigger mobile-menu-btn d-lg-none';
        toggleBtn.innerHTML = '<i class="fa-solid fa-bars"></i>';
        toggleBtn.style.marginRight = '10px';
        toggleBtn.style.border = 'none';
        toggleBtn.style.background = 'transparent';
        toggleBtn.style.color = 'var(--text-secondary)';
        toggleBtn.style.cursor = 'pointer';

        headerLeft.insertBefore(toggleBtn, headerLeft.firstChild);

        toggleBtn.addEventListener('click', function (e) {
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

// Session timer logic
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

    // 2. JWT expiration tracking
    var storedTime = sessionStorage.getItem('token_remaining_seconds');
    var setAt = sessionStorage.getItem('token_timer_set_at');
    var jwtRemainingSeconds = 900; // default 15 minutes in seconds
    var isRefreshing = false;

    if (storedTime && setAt) {
        var elapsed = Math.floor((Date.now() - parseInt(setAt)) / 1000);
        jwtRemainingSeconds = parseInt(storedTime) - elapsed;
    }

    if (jwtRemainingSeconds <= 0) {
        jwtRemainingSeconds = 0;
    }

    var jwtSetAt = Date.now();

    function updateDisplay() {
        var now = Date.now();

        // 1. Check behind-the-scenes Inactivity Timeout (5 minutes = 300 seconds)
        var inactiveElapsed = Math.floor((now - lastActivityTime) / 1000);
        if (inactiveElapsed >= 300) {
            clearInterval(interval);
            timerDisplay.textContent = "00:00";
            sessionStorage.removeItem('token_remaining_seconds');
            sessionStorage.removeItem('token_timer_set_at');
            alert("Session expired due to inactivity. Redirecting to Login.");
            window.location.href = (window.appRootPath || "/") + "Pages/Auth/Login.aspx?reason=timeout";
            return;
        }

        // 2. Calculate JWT Token Time Remaining
        var jwtElapsed = Math.floor((now - jwtSetAt) / 1000);
        var currentJwtRemaining = jwtRemainingSeconds - jwtElapsed;

        // A. If JWT expires (safety backup check)
        if (currentJwtRemaining <= 0) {
            clearInterval(interval);
            timerDisplay.textContent = "00:00";
            sessionStorage.removeItem('token_remaining_seconds');
            sessionStorage.removeItem('token_timer_set_at');
            alert("Session expired due to inactivity. Redirecting to Login.");
            window.location.href = (window.appRootPath || "/") + "Pages/Auth/Login.aspx?reason=timeout";
            return;
        }

        // B. Trigger silent refresh 2 minutes (120 seconds) before token expiration, ONLY if the user is active (not timed out yet)
        if (currentJwtRemaining <= 120 && inactiveElapsed < 300 && !isRefreshing) {
            isRefreshing = true;
            console.log("Active user session. Token expiring in less than 2 minutes. Triggering silent refresh...");
            
            var refreshUrl = (window.appRootPath || "/") + 'Pages/Auth/RefreshSession.ashx';
            fetch(refreshUrl)
                .then(function(res) {
                    if (res.status === 401) {
                        clearInterval(interval);
                        timerDisplay.textContent = "00:00";
                        sessionStorage.removeItem('token_remaining_seconds');
                        sessionStorage.removeItem('token_timer_set_at');
                        alert("Your secure session has expired. Redirecting to Login.");
                        window.location.href = (window.appRootPath || "/") + "Pages/Auth/Login.aspx?reason=timeout";
                        return null;
                    }
                    return res.json();
                })
                .then(function(data) {
                    isRefreshing = false;
                    if (data && data.success) {
                        console.log("Silent refresh successful. New token lifetime: " + data.remainingSeconds + " seconds.");
                        
                        // Reset JWT baseline variables
                        jwtRemainingSeconds = Math.floor(data.remainingSeconds);
                        jwtSetAt = Date.now();
                        
                        sessionStorage.setItem('token_remaining_seconds', jwtRemainingSeconds);
                        sessionStorage.setItem('token_timer_set_at', jwtSetAt);
                    }
                })
                .catch(function(err) {
                    isRefreshing = false;
                    console.error("Silent refresh failed: ", err);
                });
        }

        // C. Update the visual timer badge in the header with the Access Token expiration countdown
        var displayTime = Math.max(0, currentJwtRemaining);
        var minutes = Math.floor(displayTime / 60);
        var seconds = displayTime % 60;
        
        minutes = minutes < 10 ? '0' + minutes : minutes;
        seconds = seconds < 10 ? '0' + seconds : seconds;

        timerDisplay.textContent = minutes + ":" + seconds;
        
        // Save current JWT parameters back to sessionStorage for cross-page persistence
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

