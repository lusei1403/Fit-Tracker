// UI helpers that work in any web view (browser and MAUI Blazor Hybrid).
const darkQuery = window.matchMedia('(prefers-color-scheme: dark)');

/** Applies 'system' | 'light' | 'dark'. Returns whether the effective theme is dark. */
export function applyTheme(pref) {
    const root = document.documentElement;
    if (pref === 'light' || pref === 'dark') root.dataset.theme = pref;
    else delete root.dataset.theme;
    const dark = pref === 'dark' || (pref !== 'light' && darkQuery.matches);
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute('content', dark ? '#0E0F0C' : '#F3F4EF');
    return dark;
}

export function watchColorScheme(dotnetRef) {
    darkQuery.addEventListener('change', () => dotnetRef.invokeMethodAsync('OnColorSchemeChanged'));
}

export function vibrate(pattern) {
    try { if (navigator.vibrate) navigator.vibrate(pattern); } catch { /* not supported (e.g. iOS) */ }
}

// Rest timer persistence: survives reloads and the app being killed.
const REST_KEY = 'ft.rest';

export function saveRest(endsAtMs, totalSeconds, pausedMs) {
    try {
        if (endsAtMs) localStorage.setItem(REST_KEY, JSON.stringify({ endsAtMs, totalSeconds, pausedMs: typeof pausedMs === 'number' ? pausedMs : null }));
        else localStorage.removeItem(REST_KEY);
    } catch { /* storage unavailable: timer just won't survive a reload */ }
}

export function loadRest() {
    try {
        const v = JSON.parse(localStorage.getItem(REST_KEY) || 'null');
        if (v && typeof v.endsAtMs === 'number' && typeof v.totalSeconds === 'number') return v;
    } catch { /* ignore */ }
    return null;
}

// Select the number when a stepper field is focused, so typing replaces it.
// (A global listener instead of inline onfocus="…": the CSP forbids inline handlers.)
document.addEventListener('focusin', e => {
    const t = e.target;
    if (t instanceof HTMLInputElement && t.closest('.stepper')) t.select();
});

// ---- iOS-like page transitions (View Transitions API) ------------------------------------
// Internal link clicks are routed through document.startViewTransition so the old page slides
// out and the new one slides in. "Back" links slide the other way; bottom-tab links cross-fade.
// Browsers without the API (or with reduced motion) keep Blazor's normal navigation.
const canTransition = typeof document.startViewTransition === 'function';
if (canTransition) document.documentElement.classList.add('vt-nav');

function waitForRender() {
    // Resolve as soon as Blazor has applied the first render batch of the new page (a skeleton or
    // the content). Anything that loads later updates live inside the running transition.
    return new Promise(resolve => {
        const app = document.getElementById('app');
        let done = false;
        const finish = () => { if (done) return; done = true; observer.disconnect(); clearTimeout(timer); resolve(); }; // no rAF: rendering is paused during the update callback
        const observer = new MutationObserver(finish);
        observer.observe(app, { childList: true, subtree: true, characterData: true });
        const timer = setTimeout(finish, 300);
    });
}

document.addEventListener('click', e => {
    if (!canTransition || e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
    const a = e.target instanceof Element ? e.target.closest('a[href]') : null;
    if (!a || a.target || a.hasAttribute('download')) return;
    const url = new URL(a.href, document.baseURI);
    if (url.origin !== location.origin || !url.pathname.startsWith(new URL(document.baseURI).pathname)) return;
    if (url.href === location.href || (url.pathname === location.pathname && url.hash)) return;
    if (!window.Blazor || typeof window.Blazor.navigateTo !== 'function') return;

    e.preventDefault();
    e.stopImmediatePropagation();
    document.documentElement.dataset.nav =
        a.closest('.bottom-nav') ? 'tab'
        : a.getAttribute('aria-label') === 'Zurück' ? 'back'
        : 'push';
    const t = document.startViewTransition(() => { window.Blazor.navigateTo(url.href); return waitForRender(); });
    t.finished.finally(() => { delete document.documentElement.dataset.nav; });
}, true);

// ---- Bottom sheets: drag down to dismiss -----------------------------------------------
let drag = null;
document.addEventListener('pointerdown', e => {
    const sheet = e.target instanceof Element ? e.target.closest('.sheet') : null;
    if (!sheet) return;
    const body = sheet.querySelector('.sheet-body');
    // Only start from the grip/header, or from the list when it is scrolled to the top.
    if (body && body.contains(e.target) && body.scrollTop > 0) return;
    if (e.target.closest('input, textarea, select')) return;
    drag = { sheet, startY: e.clientY, dy: 0, id: e.pointerId };
});
document.addEventListener('pointermove', e => {
    if (!drag || e.pointerId !== drag.id) return;
    drag.dy = Math.max(0, e.clientY - drag.startY);
    if (drag.dy > 6) {
        drag.sheet.classList.add('dragging');
        drag.sheet.style.transform = `translateY(${drag.dy}px)`;
    }
});
const endDrag = e => {
    if (!drag || (e && e.pointerId !== drag.id)) return;
    const { sheet, dy } = drag;
    drag = null;
    sheet.classList.remove('dragging');
    if (dy > 120) {
        const close = sheet.querySelector('[aria-label="Schließen"]');
        sheet.classList.add('settle');
        sheet.style.transform = 'translateY(100%)';
        setTimeout(() => close ? close.click() : null, 180);
    } else if (dy > 0) {
        sheet.classList.add('settle');
        sheet.style.transform = '';
        setTimeout(() => sheet.classList.remove('settle'), 450);
    }
};
document.addEventListener('pointerup', endDrag);
document.addEventListener('pointercancel', endDrag);

// ---- Skeleton → content -------------------------------------------------------------------
// When a loading skeleton is replaced by the real content, the new elements glide in softly
// instead of popping in. Works for every page without per-page code.
(() => {
    const app = document.getElementById('app');
    if (!app) return;
    const isSkeleton = n => n.nodeType === 1 && (n.classList.contains('skeleton') || n.classList.contains('boot'));
    new MutationObserver(records => {
        const parents = new Set();
        for (const r of records) for (const n of r.removedNodes) if (isSkeleton(n)) parents.add(r.target);
        if (parents.size === 0) return;
        let count = 0;
        for (const r of records) {
            if (!parents.has(r.target)) continue;
            for (const n of r.addedNodes) {
                if (n.nodeType !== 1 || isSkeleton(n) || !n.isConnected || n.matches('.sheet, .sheet-backdrop, .dialog') || count++ >= 12) continue;
                n.classList.add('loaded-in');
                const done = e => { if (e.target !== n) return; n.classList.remove('loaded-in'); n.removeEventListener('animationend', done); };
                n.addEventListener('animationend', done);
            }
        }
    }).observe(app, { childList: true, subtree: true });
})();
