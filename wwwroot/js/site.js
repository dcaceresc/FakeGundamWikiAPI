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

/*!
 * Account menu: the chip in the top bar opens the panel that holds logout.
 *
 * It is a disclosure, not an ARIA menu: a real button, an expanded state on
 * that button, Escape closes it and returns focus to the chip, and a click
 * outside closes it. No dependency and no inline script.
 */
;(() => {
    'use strict'

    const setup = () => {
        const chip = document.querySelector('[data-user-chip]')
        if (!chip) {
            return
        }

        const menu = document.getElementById(chip.getAttribute('aria-controls') || '')
        if (!menu) {
            return
        }

        const setOpen = open => {
            menu.hidden = !open
            chip.setAttribute('aria-expanded', String(open))
        }

        chip.addEventListener('click', () => setOpen(menu.hidden))

        menu.addEventListener('click', event => {
            if (event.target instanceof Element && event.target.closest('a')) {
                setOpen(false)
            }
        })

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && !menu.hidden) {
                event.preventDefault()
                setOpen(false)
                chip.focus()
            }
        })

        document.addEventListener('click', event => {
            if (menu.hidden || !(event.target instanceof Element)) {
                return
            }
            if (chip.contains(event.target) || menu.contains(event.target)) {
                return
            }
            setOpen(false)
        })
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', setup)
    } else {
        setup()
    }
})()

/*!
 * Documentation tabs: one operation panel at a time.
 *
 * The markup already carries the tab roles and the first tab selected, so a
 * reader without this script still sees the first operation. Here the roving
 * tabindex, the panel switching and the arrow/Home/End keys are wired up.
 * No dependency and no inline handler.
 */
;(() => {
    'use strict'

    const setupTablist = tablist => {
        const tabs = Array.from(tablist.querySelectorAll('[role="tab"]'))
        if (tabs.length === 0) {
            return
        }

        const panels = tabs.map(tab => document.getElementById(tab.getAttribute('aria-controls') || ''))

        const select = (tab, moveFocus) => {
            const index = tabs.indexOf(tab)
            if (index < 0) {
                return
            }

            tabs.forEach((other, position) => {
                const chosen = position === index
                other.setAttribute('aria-selected', String(chosen))
                // Roving tabindex: only the selected tab sits in the tab order.
                other.tabIndex = chosen ? 0 : -1
                if (panels[position]) {
                    panels[position].hidden = !chosen
                }
            })

            if (moveFocus) {
                tab.focus()
            }
        }

        tabs.forEach(tab => {
            tab.addEventListener('click', () => select(tab, false))

            tab.addEventListener('keydown', event => {
                const index = tabs.indexOf(tab)
                let next = null

                switch (event.key) {
                    case 'ArrowRight':
                    case 'ArrowDown':
                        next = tabs[(index + 1) % tabs.length]
                        break
                    case 'ArrowLeft':
                    case 'ArrowUp':
                        next = tabs[(index - 1 + tabs.length) % tabs.length]
                        break
                    case 'Home':
                        next = tabs[0]
                        break
                    case 'End':
                        next = tabs[tabs.length - 1]
                        break
                    default:
                        return
                }

                event.preventDefault()
                select(next, true)
            })
        })

        // The server marks the first tab selected; keep panels in step with it.
        select(tabs.find(tab => tab.getAttribute('aria-selected') === 'true') || tabs[0], false)
    }

    const setup = () => {
        document.querySelectorAll('[data-tablist]').forEach(setupTablist)
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', setup)
    } else {
        setup()
    }
})()

/*!
 * Rail documentation menu: the chevron under "Docs" is a disclosure.
 *
 * The "Docs" link and the resource entries next to it stay plain anchors, so
 * the rail navigates without this script; the menu itself is server rendered
 * and hidden, and this script only opens, positions and closes it. It escapes
 * the rail's scroll container by being fixed-positioned, so it is measured and
 * placed when it opens and closes on Escape, outside clicks, scroll and resize.
 */
;(() => {
    'use strict'

    const setup = () => {
        const toggle = document.querySelector('[data-rail-docs-toggle]')
        if (!toggle) {
            return
        }

        const menu = document.getElementById(toggle.getAttribute('aria-controls') || '')
        if (!menu) {
            return
        }

        const edge = 12

        const place = () => {
            const rail = toggle.closest('.app-rail')
            const stacked = rail ? window.getComputedStyle(rail).flexDirection !== 'row' : true
            const rect = toggle.getBoundingClientRect()
            const top = stacked ? rect.top : rect.bottom + 6
            const left = stacked ? rect.right + 8 : rect.left

            menu.style.top = `${Math.max(edge, Math.min(top, window.innerHeight - menu.offsetHeight - edge))}px`
            menu.style.left = `${Math.max(edge, Math.min(left, window.innerWidth - menu.offsetWidth - edge))}px`
        }

        const setOpen = open => {
            toggle.setAttribute('aria-expanded', String(open))
            menu.hidden = !open
            if (open) {
                place()
            }
        }

        toggle.addEventListener('click', () => setOpen(menu.hidden))

        menu.addEventListener('click', event => {
            if (event.target instanceof Element && event.target.closest('a')) {
                setOpen(false)
            }
        })

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && !menu.hidden) {
                event.preventDefault()
                setOpen(false)
                toggle.focus()
            }
        })

        document.addEventListener('click', event => {
            if (menu.hidden || !(event.target instanceof Element)) {
                return
            }
            if (toggle.contains(event.target) || menu.contains(event.target)) {
                return
            }
            setOpen(false)
        })

        const close = () => {
            if (!menu.hidden) {
                setOpen(false)
            }
        }

        window.addEventListener('resize', close)
        document.addEventListener('scroll', close, true)
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', setup)
    } else {
        setup()
    }
})()

/*!
 * Listing search: the five record listings filter their own rows as the
 * operator types. Case-insensitive, announced through a polite live region,
 * and an explicit no-match state that leaves the server-rendered empty state
 * (a table with no records at all) untouched.
 */
;(() => {
    'use strict'

    const setup = () => {
        const inputs = Array.from(document.querySelectorAll('[data-list-search]'))
        if (inputs.length === 0) {
            return
        }

        inputs.forEach(input => {
            const table = document.getElementById(input.getAttribute('data-list-search') || '')
            if (!table || table.tBodies.length === 0) {
                return
            }

            const rows = Array.from(table.tBodies[0].rows)
            const status = document.querySelector(`[data-list-search-status="${table.id}"]`)
            const empty = document.querySelector(`[data-list-search-empty="${table.id}"]`)
            const singular = input.getAttribute('data-list-search-noun') || 'row'
            const plural = input.getAttribute('data-list-search-nouns') || `${singular}s`
            const scope = input.getAttribute('data-list-search-scope') || ''
            const suffix = scope === '' ? '' : ` ${scope}`

            const noun = count => count === 1 ? singular : plural

            const apply = () => {
                const query = input.value.trim()
                const needle = query.toLocaleLowerCase()
                let visible = 0

                rows.forEach(row => {
                    const matches = needle === '' || (row.textContent || '').toLocaleLowerCase().includes(needle)
                    row.hidden = !matches
                    if (matches) {
                        visible += 1
                    }
                })

                if (status) {
                    status.textContent = needle === ''
                        ? `Showing all ${rows.length} ${noun(rows.length)}${suffix}.`
                        : `${visible} of ${rows.length} ${noun(rows.length)}${suffix} match \u201c${query}\u201d.`
                }

                if (empty) {
                    empty.hidden = needle === '' || visible > 0
                }
            }

            input.addEventListener('input', apply)
            input.addEventListener('search', apply)

            // A value restored by the browser (back/forward) arrives with the
            // rows still in their server-rendered state.
            if (input.value !== '') {
                apply()
            }
        })
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', setup)
    } else {
        setup()
    }
})()
