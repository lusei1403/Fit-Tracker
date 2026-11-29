// Kept out of index.html so the Content-Security-Policy can forbid inline scripts.
if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });
}
