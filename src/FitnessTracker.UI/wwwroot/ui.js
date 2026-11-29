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

export function vibrate(ms) {
    if (navigator.vibrate) navigator.vibrate(ms);
}
