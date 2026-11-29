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

export function saveRest(endsAtMs, totalSeconds) {
    try {
        if (endsAtMs) localStorage.setItem(REST_KEY, JSON.stringify({ endsAtMs, totalSeconds }));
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
