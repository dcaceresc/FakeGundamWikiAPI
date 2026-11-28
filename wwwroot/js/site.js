// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

function modalOpen(route, titulo, size, xclose, scroll) {
    const modalElement = document.getElementById('modal');
    const modalSize = document.getElementById('modalSize');
    // Callers may omit the size; the dialog keeps its default width instead of
    // ending up with the literal "undefined" class.
    modalSize.className = 'modal-dialog' + (size ? ' ' + size : '');

    const modalTitle = document.getElementById('modalTitle');
    modalTitle.innerHTML = titulo;

    // The shared partial still points aria-labelledby at a stale id, so name the
    // dialog after the title this call just set.
    modalElement.setAttribute('aria-labelledby', 'modalTitle');

    const modalHeader = document.querySelector('.modal-header');
    // A previous open may have left its close button behind; keep exactly one.
    const previousClose = modalHeader.querySelector('#btnClose');
    if (previousClose) {
        previousClose.remove();
    }
    if (xclose) {
        const btnClose = document.createElement('button');
        btnClose.setAttribute('type', 'button');
        btnClose.setAttribute('id', 'btnClose');
        // Bootstrap 5.3 flips the close icon through [data-bs-theme="dark"].
        btnClose.setAttribute('class', 'btn-close');
        btnClose.setAttribute('data-bs-dismiss', 'modal');
        btnClose.setAttribute('aria-label', 'Close');
        modalHeader.appendChild(btnClose);
    }

    if (scroll) {
        modalSize.classList.add('modal-dialog-scrollable');
    }

    const modalBody = document.getElementById('modalBody');
    modalBody.innerHTML = ''; // Limpiar el contenido previo
    fetch(route)
        .then(response => {
            if (!response.ok) {
                throw new Error('Network response was not ok');
            }
            return response.text();
        })
        .then(data => {
            modalBody.innerHTML = data;
            const modal = new bootstrap.Modal(document.getElementById('modal'));
            modal.show();
        })
        .catch(error => {
            console.error('Fetch error:', error);
        });
}

/*!
 * Colour mode switch for the application shell.
 *
 * The initial value is applied by js/theme-init.js before the first paint.
 * This script keeps the switch state in sync, persists the operator's choice
 * in localStorage and follows the system while no explicit choice exists.
 * The legacy dropdown used by the standalone /admin login page is kept working.
 */
(() => {
    'use strict'

    const storageKey = 'theme'
    const root = document.documentElement
    const darkQuery = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null

    const getStoredTheme = () => {
        try {
            const stored = window.localStorage.getItem(storageKey)
            return stored === 'light' || stored === 'dark' ? stored : null
        } catch (error) {
            return null
        }
    }

    const setStoredTheme = theme => {
        try {
            window.localStorage.setItem(storageKey, theme)
        } catch (error) {
            // Storage can be unavailable (private mode); the switch still works.
        }
    }

    const getSystemTheme = () => darkQuery && darkQuery.matches ? 'dark' : 'light'
    const getTheme = () => root.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light'

    const renderShellSwitch = theme => {
        root.setAttribute('data-bs-theme', theme)

        document.querySelectorAll('[data-theme-toggle]').forEach(toggle => {
            const next = theme === 'dark' ? 'light' : 'dark'
            toggle.setAttribute('aria-pressed', String(theme === 'dark'))
            toggle.setAttribute('aria-label', `Theme: ${theme}. Switch to ${next}.`)

            const label = toggle.querySelector('[data-theme-label]')
            if (label) {
                label.textContent = theme === 'dark' ? 'Dark' : 'Light'
            }

            const icon = toggle.querySelector('[data-theme-icon]')
            if (icon) {
                icon.className = theme === 'dark' ? 'bi bi-moon-stars-fill' : 'bi bi-sun-fill'
            }
        })
    }

    // The standalone /admin login page still renders the Bootstrap docs dropdown.
    const renderLegacyDropdown = preference => {
        const switcher = document.querySelector('#bd-theme')
        if (!switcher) {
            return
        }

        const active = document.querySelector(`[data-bs-theme-value="${preference}"]`)
        if (!active) {
            return
        }

        document.querySelectorAll('[data-bs-theme-value]').forEach(element => {
            element.classList.remove('active')
            element.setAttribute('aria-pressed', 'false')
        })

        active.classList.add('active')
        active.setAttribute('aria-pressed', 'true')

        const activeIcon = document.querySelector('.theme-icon-active use')
        const icon = active.querySelector('svg use')
        if (activeIcon && icon) {
            activeIcon.setAttribute('href', icon.getAttribute('href'))
        }

        const text = document.querySelector('#bd-theme-text')
        if (text) {
            switcher.setAttribute('aria-label', `${text.textContent} (${preference})`)
        }
    }

    const apply = theme => {
        renderShellSwitch(theme)

        const status = document.getElementById('theme-status')
        if (status) {
            status.textContent = `Theme switched to ${theme}.`
        }
    }

    // Shell pages already applied this in <head>; standalone pages get it here.
    renderShellSwitch(getStoredTheme() ?? getSystemTheme())
    renderLegacyDropdown(getStoredTheme() ?? 'auto')

    window.addEventListener('DOMContentLoaded', () => {
        renderShellSwitch(getTheme())
        renderLegacyDropdown(getStoredTheme() ?? 'auto')

        document.querySelectorAll('[data-theme-toggle]').forEach(toggle => {
            toggle.addEventListener('click', () => {
                const theme = getTheme() === 'dark' ? 'light' : 'dark'
                setStoredTheme(theme)
                apply(theme)
            })
        })

        document.querySelectorAll('[data-bs-theme-value]').forEach(toggle => {
            toggle.addEventListener('click', () => {
                const preference = toggle.getAttribute('data-bs-theme-value')
                const theme = preference === 'light' || preference === 'dark' ? preference : getSystemTheme()
                setStoredTheme(preference)
                apply(theme)
                renderLegacyDropdown(preference)
            })
        })
    })

    if (darkQuery) {
        darkQuery.addEventListener('change', () => {
            if (!getStoredTheme()) {
                renderShellSwitch(getSystemTheme())
                renderLegacyDropdown('auto')
            }
        })
    }
})()
