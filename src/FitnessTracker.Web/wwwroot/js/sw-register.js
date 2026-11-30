// Kept out of index.html so the Content-Security-Policy can forbid inline scripts.
// Registers the service worker, checks for a new version whenever the app is opened
// or comes back to the foreground, and offers a one-tap reload once it is installed.
if ('serviceWorker' in navigator) {
    let hadController = !!navigator.serviceWorker.controller;

    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(reg => {
        const check = () => reg.update().catch(() => { /* offline: try again later */ });
        document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') check(); });
        setInterval(check, 30 * 60 * 1000);
    });

    // The new worker activates itself (skipWaiting + clients.claim); when it takes over a page
    // that was already controlled, a new version is ready.
    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (!hadController) { hadController = true; return; } // first install, not an update
        showUpdateBanner();
    });

    function showUpdateBanner() {
        if (document.querySelector('.update-banner')) return;
        const bar = document.createElement('div');
        bar.className = 'update-banner';
        bar.setAttribute('role', 'status');
        const text = document.createElement('span');
        text.textContent = 'Neue Version verfügbar';
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = 'Neu laden';
        button.addEventListener('click', () => location.reload());
        bar.append(text, button);
        document.body.append(bar);
    }
}
