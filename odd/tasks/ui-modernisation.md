# Modernización de la interfaz
Scope: improve the portfolio-facing UI of FakeGundamWikiAPI (documentation site + admin) without changing server contracts.

## Specs
- S1: "quiero una propuesta de mejorar la ui actualiza bootstrap y bootstrap icon genera una rama diferente".
- S2: Chosen path: "Empezar con diseño (Nivel 4)" — artboards in `design/` first, implementation only after a direction is chosen.
- S3: Current stack to respect: Bootstrap 5.3.2, Bootstrap Icons 1.11.3, dark theme via `data-bs-theme="dark"`, 42 Razor views with tables, forms, cards, modals and offcanvas.
- S4: Target versions for implementation: Bootstrap 5.3.9, Bootstrap Icons 1.13.2 (same major, no breaking changes).
- S5: The design must serve the real content: universes, series, mobile suits, characters, roles and users, with authentic domain names, not placeholders.

## Tasks
- T1 [S2,S3,S5] Author three structurally different artboards for the documentation home and resource pages, plus the manifest. Route: delegated writer. Status: in progress. Commit: pending.
- T2 [S1,S4] Once a direction is chosen, update Bootstrap and Bootstrap Icons and apply the chosen direction. Route: pending. Status: pending. Commit: pending.

## Log
- L1: Branch `ui/bootstrap-modern` created from `master` for this work.
- L2: `gentle_design` list reports no designs, no system board and no design sources, so no design system sync applies.
- L3: Direcciones de diseño en `design/gundam-wiki-ui/`: `01-hangar-console.html`, `02-catalog-boards.html`, `03-inspector-split.html` (alternativas; aún sin artboard elegido).
- L4: Verified: three artboards plus `design.json`, no external URL in any file, real domain content, WCAG AA contrast audited (lowest 5.05:1), keyboard and reduced-motion honoured, and a headless render check at 1440 and narrow widths with the defects it found already fixed. No design sources exist, so no design-system sync applied.
- L5: Chosen direction: `03-inspector-split.html` (both themes, icon rail, master-detail). Implementation proceeds in units: shell and dependencies first, then page migrations.
- S6: Bootstrap moves to 5.3.9 and Bootstrap Icons to 1.13.2 through `libman.json`, with the `libman` tool recorded in `.config/dotnet-tools.json` so the restore is reproducible.
- S7: The application shell follows the chosen direction: icon rail navigation, both colour modes with a persisted switch, and tokens taken from the chosen artboard, while every existing route keeps working and the server contracts are untouched.
- S8: Server behaviour does not change: the 12-test suite stays green and no Razor view loses a route, form field or antiforgery token.

### Tasks
- T2.1 [S6] Update the front-end dependencies and make the restore reproducible. Route: delegated writer. Status: in progress. Commit: pending.
- T2.2 [S7,S8] Apply the artboard 03 shell (rail, theme switch, tokens) to the shared layouts. Route: delegated writer. Status: pending. Commit: pending.
- T2.3 [S7] Migrate documentation pages to the new shell. Route: pending. Status: pending. Commit: pending.
- T2.4 [S7] Migrate maintainer pages (tables, forms, modals) to the new shell. Route: pending. Status: pending. Commit: pending.
