/* PharmaNova service worker
 *
 * Strategy (kept deliberately conservative because this is an authenticated
 * pharmacy system):
 *   - HTML pages and all data/API/export requests: NEVER cached. Always network.
 *     If the network is down for a page navigation, show /offline.html.
 *   - Static assets (css, js, fonts, images, icons, libs): stale-while-revalidate.
 *   - Everything non-GET or cross-origin is ignored.
 *
 * Bump CACHE_VERSION when you change the precache list or this file's logic.
 */

const CACHE_VERSION = 'v2';
const STATIC_CACHE = `pharmanova-static-${CACHE_VERSION}`;
const OFFLINE_URL = '/offline.html';

const PRECACHE_URLS = [
    OFFLINE_URL,
    '/manifest.webmanifest',
    '/icons/icon-192.png',
    '/icons/icon-512.png',
    '/icons/apple-touch-icon.png',
    '/lib/bootstrap/dist/css/bootstrap.min.css',
    '/lib/bootstrap/dist/js/bootstrap.bundle.min.js',
    '/lib/jquery/dist/jquery.min.js'
];

const STATIC_PATH_PREFIXES = ['/css/', '/js/', '/lib/', '/icons/'];
const STATIC_DESTINATIONS = ['style', 'script', 'font', 'image'];

self.addEventListener('install', (event) => {
    event.waitUntil(
        caches.open(STATIC_CACHE).then((cache) => cache.addAll(PRECACHE_URLS))
    );
    // No skipWaiting() here on purpose: the page asks the user first (see pwa.js),
    // so a new version never swaps in the middle of someone filling a form.
});

self.addEventListener('activate', (event) => {
    event.waitUntil((async () => {
        const keys = await caches.keys();
        await Promise.all(
            keys
                .filter((key) => key.startsWith('pharmanova-') && key !== STATIC_CACHE)
                .map((key) => caches.delete(key))
        );

        if (self.registration.navigationPreload) {
            await self.registration.navigationPreload.enable();
        }

        await self.clients.claim();
    })());
});

self.addEventListener('message', (event) => {
    if (event.data && event.data.type === 'SKIP_WAITING') {
        self.skipWaiting();
    }
});

self.addEventListener('fetch', (event) => {
    const request = event.request;

    if (request.method !== 'GET') {
        return;
    }

    const url = new URL(request.url);
    if (url.origin !== self.location.origin) {
        return;
    }

    // Page navigations: network only, offline page as fallback. Never cache HTML.
    if (request.mode === 'navigate') {
        event.respondWith(handleNavigation(event));
        return;
    }

    // Static assets: stale-while-revalidate.
    if (isStaticAsset(request, url)) {
        event.respondWith(staleWhileRevalidate(request));
        return;
    }

    // Anything else (grid data, exports, JSON): go straight to the network.
});

function isStaticAsset(request, url) {
    if (url.pathname === '/service-worker.js') {
        return false;
    }
    return STATIC_PATH_PREFIXES.some((prefix) => url.pathname.startsWith(prefix))
        || STATIC_DESTINATIONS.includes(request.destination);
}

async function handleNavigation(event) {
    try {
        const preload = await event.preloadResponse;
        if (preload) {
            return preload;
        }
        return await fetch(event.request);
    } catch (error) {
        const cache = await caches.open(STATIC_CACHE);
        const offline = await cache.match(OFFLINE_URL);
        return offline || new Response('You are offline.', {
            status: 503,
            headers: { 'Content-Type': 'text/plain; charset=utf-8' }
        });
    }
}

async function staleWhileRevalidate(request) {
    const cache = await caches.open(STATIC_CACHE);
    const cached = await cache.match(request);

    const network = fetch(request)
        .then((response) => {
            if (response && response.ok && response.type === 'basic') {
                cache.put(request, response.clone());
            }
            return response;
        })
        .catch(() => null);

    if (cached) {
        // Answer instantly from cache; the background fetch above refreshes it for next time.
        return cached;
    }

    const response = await network;
    return response || Response.error();
}