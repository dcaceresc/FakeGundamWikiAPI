// Applies the colour mode before the first paint so the shell never flashes the
// wrong theme. The operator's saved choice wins; otherwise the system setting is
// used. Kept dependency-free because it runs synchronously in <head>.
(function () {
    'use strict';

    var key = 'theme';
    var stored = null;

    try {
        stored = window.localStorage.getItem(key);
    } catch (error) {
        stored = null;
    }

    var theme = stored === 'light' || stored === 'dark'
        ? stored
        : (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');

    document.documentElement.setAttribute('data-bs-theme', theme);
})();
