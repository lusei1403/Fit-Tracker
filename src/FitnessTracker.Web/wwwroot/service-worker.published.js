// Offline support for the published app: on install, every asset listed in
// service-worker-assets.js is cached; afterwards the app is served cache-first,
// so it starts and works without a network connection.
// See https://aka.ms/blazor-offline-considerations

self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall(event).then(() => self.skipWaiting())));
self.addEventListener('activate', event => event.waitUntil(onActivate(event).then(() => self.clients.claim())));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));

const cacheNamePrefix = 'offline-cache-';
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;
const offlineAssetsInclude = [ /\.dll$/, /\.pdb$/, /\.wasm/, /\.html/, /\.js$/, /\.json$/, /\.css$/, /\.woff2?$/, /\.png$/, /\.jpe?g$/, /\.gif$/, /\.ico$/, /\.blat$/, /\.dat$/ ];
const offlineAssetsExclude = [ /^service-worker\.js$/ ];

// Resolve assets relative to the service worker's own location, so the app also works
// when hosted in a sub folder (e.g. https://<user>.github.io/<repo>/).
const baseUrl = new URL('./', self.location);
const manifestUrlList = self.assetsManifest.assets.map(asset => new URL(asset.url, baseUrl).href);

async function onInstall(event) {
    console.info('Service worker: Install');

    // Fetch and cache all matching items from the assets manifest
    const assetsRequests = self.assetsManifest.assets
        .filter(asset => offlineAssetsInclude.some(pattern => pattern.test(asset.url)))
        .filter(asset => !offlineAssetsExclude.some(pattern => pattern.test(asset.url)))
        // index.html is excluded from the integrity check because deployments rewrite its
        // <base href> for sub-folder hosting (see .github/workflows/deploy.yml).
        .map(asset => new Request(asset.url, {
            integrity: asset.url.endsWith('.html') ? '' : asset.hash,
            cache: 'no-cache',
        }));
    await caches.open(cacheName).then(cache => cache.addAll(assetsRequests));
}

async function onActivate(event) {
    console.info('Service worker: Activate');

    // Delete unused caches
    const cacheKeys = await caches.keys();
    await Promise.all(cacheKeys
        .filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName)
        .map(key => caches.delete(key)));
}

async function onFetch(event) {
    let cachedResponse = null;
    if (event.request.method === 'GET') {
        // For all navigation requests, try to serve index.html from cache,
        // unless that request is for an offline resource.
        // If you need some URLs to be server-rendered, edit the following check to exclude those URLs
        const shouldServeIndexHtml = event.request.mode === 'navigate'
            && !manifestUrlList.some(url => url === event.request.url);

        const request = shouldServeIndexHtml ? 'index.html' : event.request;
        const cache = await caches.open(cacheName);
        // ignoreSearch: libraries append cache-busting queries (e.g. ApexCharts' "?ver=").
        // Safe because the whole cache is replaced per build.
        cachedResponse = await cache.match(request, { ignoreSearch: true });
    }

    return cachedResponse || fetch(event.request);
}
