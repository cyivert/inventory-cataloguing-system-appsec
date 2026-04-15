// FILE        : site.js
// PROJECT     : Secure Client–Server Application
// PROGRAMMER  : Cy Iver Torrefranca
// DESCRIPTION :
//   Session idle-timeout manager.
//   After IDLE_TIMEOUT_MS of inactivity the user sees a warning modal with a
//   60-second countdown. Clicking "Stay signed in" pings /Account/KeepAlive
//   (refreshes the sliding auth cookie) and resets the idle timer. If the
//   countdown reaches 0 without a response, the hidden logout form is submitted,
//   invalidating the session and redirecting to the login page.
//
//   Activity is tracked via mousemove / keydown / click / scroll / touchstart.
//   Listeners are removed while the warning is visible so a stray mouse move
//   does not silently dismiss the modal.

(function () {
    'use strict';

    var IDLE_TIMEOUT_MS  = 15 * 60 * 1000;   // 15 minutes of inactivity
    var WARN_DURATION_S  = 60;                // seconds shown in countdown

    var modal       = document.getElementById('sessionTimeoutModal');
    var countEl     = document.getElementById('sessionCountdown');
    var logoutForm  = document.getElementById('sessionTimeoutLogoutForm');

    // Only activate on authenticated pages — all three elements are injected by
    // _Layout.cshtml only when User.Identity.IsAuthenticated is true.
    if (!modal || !countEl || !logoutForm) { return; }

    var idleTimer      = null;
    var countdownTimer = null;
    var bsModal        = null;

    // Idle timer

    function resetIdleTimer() {
        clearTimeout(idleTimer);
        idleTimer = setTimeout(showWarning, IDLE_TIMEOUT_MS);
    }

    // Warning modal

    function showWarning() {
        // Stop tracking activity while the modal is open — prevents mouse movement
        // from silently resetting the timer behind the modal.
        removeActivityListeners();

        var secondsLeft = WARN_DURATION_S;
        countEl.textContent = secondsLeft;

        if (!bsModal) {
            bsModal = new bootstrap.Modal(modal, { backdrop: 'static', keyboard: false });
        }
        bsModal.show();

        countdownTimer = setInterval(function () {
            secondsLeft -= 1;
            countEl.textContent = secondsLeft;
            if (secondsLeft <= 0) {
                clearInterval(countdownTimer);
                countdownTimer = null;
                forceLogout();
            }
        }, 1000);
    }

    // "Stay signed in" handler — called by the modal button

    function stayActive() {
        clearInterval(countdownTimer);
        countdownTimer = null;

        if (bsModal) { bsModal.hide(); }

        // Ping server to refresh the sliding auth cookie without a page reload.
        // Errors are silently ignored — if the server is unreachable the cookie
        // will expire naturally and the next navigation will redirect to login.
        fetch('/Account/KeepAlive', { credentials: 'same-origin' })
            .catch(function () { /* intentionally ignored */ });

        // Resume activity tracking and reset the idle timer
        addActivityListeners();
        resetIdleTimer();
    }

    // Force-logout — countdown hit 0

    function forceLogout() {
        if (bsModal) { bsModal.hide(); }
        // Submit the hidden CSRF-safe form to POST /Account/Logout
        logoutForm.submit();
    }

    // Activity listeners

    var ACTIVITY_EVENTS = ['mousemove', 'keydown', 'click', 'scroll', 'touchstart'];

    function addActivityListeners() {
        ACTIVITY_EVENTS.forEach(function (evt) {
            document.addEventListener(evt, resetIdleTimer, { passive: true });
        });
    }

    function removeActivityListeners() {
        ACTIVITY_EVENTS.forEach(function (evt) {
            document.removeEventListener(evt, resetIdleTimer);
        });
    }

    // Expose stayActive on window so the modal button's onclick can reach it
    window.sessionTimeout = { stayActive: stayActive };

    // Start
    addActivityListeners();
    resetIdleTimer();

}());
