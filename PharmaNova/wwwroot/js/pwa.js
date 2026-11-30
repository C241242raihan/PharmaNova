/* PharmaNova PWA client logic.
 * - Registers the service worker
 * - Shows an "update available" toast (user decides when to reload)
 * - Handles the "Install app" button (any element with [data-pwa-install])
 * - Shows a slim offline / back-online banner
 * Works on any page; UI elements are created here, so no markup is required.
 */
(function () {
    'use strict';

    // ---------- helpers ----------
    /**
     * @param {string} tag
     * @param {string} [className]
     * @param {string} [text]
     * @returns {any}
     */
    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) { node.className = className; }
        if (text) { node.textContent = text; }
        return node;
    }

    function isStandalone() {
        return window.matchMedia('(display-mode: standalone)').matches
            || /** @type {any} */ (window.navigator).standalone === true;
    }

    // ---------- offline banner ----------
    /** @type {any} */
    var banner = null;
    var bannerTimer = null;

    /**
     * @param {string} message
     * @param {string} kind
     * @param {number} [autoHideMs]
     */
    function showBanner(message, kind, autoHideMs) {
        if (!banner) {
            banner = el('div', 'pwa-banner');
            banner.setAttribute('role', 'status');
            banner.setAttribute('aria-live', 'polite');
            document.body.appendChild(banner);
        }
        clearTimeout(bannerTimer);
        banner.textContent = message;
        banner.className = 'pwa-banner pwa-banner-' + kind + ' show';
        if (autoHideMs) {
            bannerTimer = setTimeout(hideBanner, autoHideMs);
        }
    }

    function hideBanner() {
        if (banner) { banner.classList.remove('show'); }
    }

    window.addEventListener('offline', function () {
        showBanner('You are offline. Some actions may not work until you reconnect.', 'offline');
    });

    window.addEventListener('online', function () {
        showBanner('Back online.', 'online', 3000);
    });

    if (!navigator.onLine) {
        showBanner('You are offline. Some actions may not work until you reconnect.', 'offline');
    }

    // ---------- update toast ----------
    /** @param {ServiceWorker} worker */
    function showUpdateToast(worker) {
        if (document.getElementById('pwaUpdateToast')) { return; }

        var toast = el('div', 'pwa-toast');
        toast.id = 'pwaUpdateToast';
        toast.setAttribute('role', 'alert');

        var text = el('div', 'pwa-toast-text', 'A new version of PharmaNova is available.');
        var actions = el('div', 'pwa-toast-actions');

        var later = el('button', 'btn btn-sm btn-outline-secondary', 'Later');
        later.type = 'button';
        later.addEventListener('click', function () { toast.remove(); });

        var update = el('button', 'btn btn-sm btn-primary', 'Update');
        update.type = 'button';
        update.addEventListener('click', function () {
            update.disabled = true;
            update.textContent = 'Updating...';
            worker.postMessage({ type: 'SKIP_WAITING' });
        });

        actions.appendChild(later);
        actions.appendChild(update);
        toast.appendChild(text);
        toast.appendChild(actions);
        document.body.appendChild(toast);
    }

    // ---------- service worker registration ----------
    if ('serviceWorker' in navigator) {
        var refreshing = false;

        navigator.serviceWorker.addEventListener('controllerchange', function () {
            if (refreshing) { return; }
            refreshing = true;
            window.location.reload();
        });

        window.addEventListener('load', function () {
            navigator.serviceWorker.register('/service-worker.js', { scope: '/' })
                .then(function (registration) {
                    // A new worker was already waiting when the page loaded.
                    if (registration.waiting && navigator.serviceWorker.controller) {
                        showUpdateToast(registration.waiting);
                    }

                    registration.addEventListener('updatefound', function () {
                        var installing = registration.installing;
                        if (!installing) { return; }
                        installing.addEventListener('statechange', function () {
                            if (installing && installing.state === 'installed' && navigator.serviceWorker.controller) {
                                showUpdateToast(installing);
                            }
                        });
                    });

                    // Re-check for a new version every hour while the app stays open.
                    setInterval(function () { registration.update(); }, 60 * 60 * 1000);
                })
                .catch(function (error) {
                    console.warn('Service worker registration failed:', error);
                });
        });
    }

    // ---------- install button ----------
    /** @type {any} */
    var deferredPrompt = null;

    function installButtons() {
        return document.querySelectorAll('[data-pwa-install]');
    }

    /** @param {boolean} visible */
    function setInstallVisible(visible) {
        installButtons().forEach(function (button) {
            button.classList.toggle('d-none', !visible);
        });
    }

    window.addEventListener('beforeinstallprompt', function (event) {
        event.preventDefault();
        deferredPrompt = event;
        if (!isStandalone()) { setInstallVisible(true); }
    });

    window.addEventListener('appinstalled', function () {
        deferredPrompt = null;
        setInstallVisible(false);
    });

    document.addEventListener('DOMContentLoaded', function () {