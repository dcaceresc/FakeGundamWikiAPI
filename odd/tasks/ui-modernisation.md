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
- L6: T2.1 and T2.2 done by a delegated writer. Bootstrap 5.3.9 and Bootstrap Icons 1.13.2 restored through libman (tool pinned in `.config/dotnet-tools.json`); shared layouts now carry the artboard 03 shell: icon rail, both colour modes with a system-first persisted switch and no flash of the wrong theme, tokens in `site.css`. Parent spot check: build 0 errors, suite 12/12, Bootstrap 5.3.9 and Icons 1.13.2 confirmed in the restored assets, Chromium renders the six key routes at 1440 and 820 px without console errors.
- L7: Defect found while verifying: `/Docs` returns 500 on a brand-new database because the example seed is absent (`ExampleCodeViewModel.First()`). That matters here because the Render Free deployment reseeds on every cold start, so the documentation page would break in production. Tracked as T2.5.
- L8: T2.5 fixed with a test first: `DocumentationPageRendersWhenTheExampleTableIsEmpty` returned 500 on a fresh database (RED), and `/Docs`, `/Docs/Universes`, `/Docs/Users` return 200 after `ExampleCodeViewModel` tolerates a missing example (GREEN). Suite 13/13 fresh and 13/13 on the restored copy. This matters for the Free Render deployment, where every cold start starts from an empty example table.
- L9: T2.3 done: documentation index and the eight resource pages now use the direction's vocabulary (breadcrumb hero, verb + endpoint chips, dense resource and operation lists, restyled code panels with copy and the existing response toggle) plus explicit empty states, which matter because a fresh database seeds no examples. Verified 18/18 route/theme/width combinations at 200 with no console errors and no overflow; contrast audited, lowest 4.75:1; suite 13/13.
- L10: Checked the deployment path after the writer's warning: with the publish folder as working directory and the database copied next to the binary, the published app serves `/health` and `/Docs` with 200. A run from an unrelated directory fails because the relative SQLite path resolves there; that does not match the container, whose `WORKDIR` is `/App` and whose image ships the database. Recorded as a follow-up, not a blocker.
- L11: T2.4 done: maintainer and security listings, create/edit modals and the standalone admin login use the direction's vocabulary with dense tables in scroll containers, explicit empty states, per-row consequence notes and token-based field chrome. No binding surface changed (attribute-level diff checked). Verified 20 listing renders, 40 modal renders, 10 empty states and 4 login renders at 1440/820 in both modes with no console errors or overflow; real login POST still redirects with the cookie; contrast AA; suite 13/13.
- L12: Defects found, pre-existing and left out of that unit because controllers were out of scope: the Examples toggle link issues GET against a POST-only action (405), the Roles toggle link targets a non-existent action (404), and the Roles edit form posts to Create. Tracked as T2.6.
- L13: T2.6 fixed at view level without touching controllers: the Examples toggle is now a POST form (it was a link against a POST-only action, so it answered 405), and the Roles listing no longer offers Edit or Pause controls, because `RolesController` has no Edit POST or Toggle action; the MVC area therefore points readers to the API, which does implement rename (`PUT /api/roles`) and toggle (`DELETE /api/roles/{id}`). Build 0 errors, suite 13/13, `/admin` still 200.
- L14: Native review could not fit the whole branch: `lens_context_budget_exceeded` before any authority existed, first with the vendored `wwwroot/lib` assets in range and again without them. Per the provider continuation, the branch history was regrouped into reviewable units (assets, shell, docs, admin, notes) keeping the final tree byte-identical (verified with `git diff`), and each unit was then assessed on its own.
- L15: Outcomes: assets commit not reviewed (restored third-party files only); shell commit medium, `reviewDue: false`; admin/security commit reviewed and **approved** (review-e6f9932a3e34af47, authority burned) with one advisory about a contradictory Roles note, now fixed; docs and notes commits pending assessment. A backup ref `backup/ui-before-split` keeps the pre-split history.
- L16: Review advisory on the Roles note was a consequence of imprecise log wording: the MVC area has no rename/toggle, but the API module does implement them, so the view text is accurate. The log line above is corrected instead of the view.

## T3 — Refinamiento de navegación y contenido
User feedback (verbatim intent): the landing page still uses the old design; the docs page has a max width with nothing on its right; the docs page lists every section below the intro, which makes no sense — entering docs should show Auth while the left sidebar keeps the resource dropdown; when signed in as admin the offcanvas and the admin link are redundant because the rail already links them; the admin tables need a search box; the GitHub link and logout belong in the top bar, GitHub to the left of the theme button and logout inside a dropdown opened from the admin user chip.
- S9: `Views/Home/Index.cshtml` uses the same shell vocabulary (tokens, typography, sections) as the migrated pages.
- S10: The documentation content area uses the full available width; no artificial max width with an empty right column.
- S11: `/Docs` renders the Auth documentation directly, with no resource grid below it; the rail keeps the resource navigation.
- S12: An authenticated administrator sees no offcanvas toggle and no separate admin link in the top bar.
- S13: The five maintainer/security listings have a search control that filters rows, announces the result count and reports when nothing matches.
- S14: The top bar keeps the GitHub link immediately left of the theme switch, and logout moves into a dropdown opened from the user chip.

### Tasks
- T3.1 [S9-S14] Implement the six refinements, keeping routes, forms and server behaviour untouched. Route: delegated writer. Status: in progress. Commit: pending.
- L17: T3.1 done: home rebuilt on the shell vocabulary with its content checked against the old page (42/42 endpoint rows, same links and handler); `.doc-page` max width removed with the reading measure moved to prose and code; `/Docs` renders the Auth documentation with the resource grid removed; the offcanvas toggle and admin link render only for non-administrators; the five listings gained a labelled search with a live count and a no-match panel; GitHub sits immediately left of the theme switch and logout moved into a chip-opened disclosure with Escape and outside-click handling. Verified in a headless browser over 1440/820 in both modes with no console errors, no overflow, AA contrast and reduced motion; suite 13/13.
- L18: Checked the writer's two doubts. `GET /admin` answers 200 and the anonymous top-bar link is a literal `href="/admin"`, so there is no 405. The fresh-database seed is genuinely broken: it creates 1 user, 1 role and 0 role assignments, and the stored password is not hashed, so the seeded administrator cannot sign in on a brand-new database — which is every cold start on the Free Render instance. Tracked as T4.

## T4 — Sembrado inicial del administrador
Confirmed defect: a brand-new database seeds 1 user, 1 role and 0 role assignments, and stores the password without hashing, so the seeded administrator cannot sign in anywhere the database is recreated (every cold start on the Free Render instance).
- S15: The seeded administrator stores a hashed password and holds the Administrator role, so a fresh database can authenticate through both the API and the MVC form.
- S16: The demo credentials are not seeded in Production unless the deployment explicitly provides them through configuration, so a public instance does not ship a known password.

### Tasks
- T4.1 [S15,S16] Fix the seed and gate it by environment/configuration with tests for both paths. Route: delegated writer. Status: in progress. Commit: pending.
- L19: T4.1 done: the seed hashes the password with `AuthenticationService.HashPassword`, resolves the role once and assigns it, and gates the demo account by environment. Development seeds the documented demo administrator; other environments seed `Seed:AdminUserName` only when `Seed:AdminPassword` is supplied. Three new tests cover Development login through both the API and the MVC form, Production without configuration (404, no administrator) and Production with configuration. Suite 16/16 fresh and 16/16 on the restored copy.
- L20: `render.yaml` now declares `Seed__AdminUserName` (plain value) and `Seed__AdminPassword` (`sync: false`) because a Production instance seeds no administrator otherwise, and `docs/render-deploy.md` lists the variable. Existing databases are not rewritten: only a brand-new one gets the fixed seed.
- L21: Independent verification: S15 and S16 met, RED at the previous commit (3 failing seed tests) and GREEN after the fix, no password reaches any captured log, configured and demo accounts are correctly separated, restarts are idempotent, and an existing database keeps its rows. Its advisories were documentation wording only (the Blueprint value versus secret distinction and an exception for Development with an explicit password); both are corrected here.

## T5 — Navegación y operaciones en pestañas
User feedback: remove the "Areas" button and the offcanvas it opens; render the documentation operations (GET, Create, PUT, DELETE) as tabs so a reader finds what they need quickly; remove the max width on `.maint-page` so the admin pages follow the same design; and in the left sidebar make "Docs" a dropdown that opens the documentation options.
- S17: No "Areas" control and no offcanvas exists in the interface; the rail is the only navigation.
- S18: Each documentation resource page presents its operations as tabs, one panel visible at a time, operable by keyboard with the arrow keys, Home and End.
- S19: Maintainer and security pages use the full available width, with no `.maint-page` max width.
- S20: In the rail, "Docs" opens a dropdown listing the documentation options (Auth and the eight resources), with `aria-expanded`, Escape and outside-click handling, and a visible current-page state.

### Tasks
- T5.1 [S17-S20] Implement the four refinements without touching routes, forms or server behaviour. Route: delegated writer. Status: in progress. Commit: pending.
- L22: T5.1 done: the Areas control and its offcanvas drawer are gone (0 hooks in the shared header), documentation operations render as an ARIA tablist with roving tabindex, arrows/Home/End and a `<noscript>` fallback that stacks the panels, `.maint-page` lost its max width with the form measure moved to `.maint-form`, and the rail "Docs" entry is a server-rendered disclosure with `aria-expanded`, `aria-current`, Escape and outside-click handling. Verified over 6 routes × 2 widths × 2 themes: 24 combinations, no console errors, no overflow, tabs switch by click and keyboard, Copy and the response toggle still work inside tabs, AA contrast. Suite 16/16.

## T6 — Grupos desplegables en el raíl
User correction: the dropdown was not what they wanted. The rail must show only a "Docs" button; pressing it reveals the documentation entries below it, inline. Likewise, "Administration" replaces the individual admin entries: pressing it reveals those entries below.
- S21: The rail renders two collapsible groups, "Docs" and "Administration", each triggered by its own row, with the children rendered inline beneath the trigger inside the rail (no floating or fixed-positioned panel).
- S22: Each group exposes `aria-expanded` on its trigger, keeps the children reachable without JavaScript, marks the current page, and opens automatically when the current page belongs to it.

### Tasks
- T6.1 [S21,S22] Replace the floating Docs menu with inline collapsible groups for Docs and Administration. Route: delegated writer. Status: in progress. Commit: pending.
- L23: T6.1 done: the floating menu is gone (0 references) and the rail now has two inline collapsible groups, "Docs" and "Administration", each a button with `aria-expanded` whose children render in normal flow directly beneath it. The groups auto-open when the current page belongs to them, mark the current page, work with keyboard, and degrade to visible links without JavaScript. The eight duplicated resource anchors that lived at rail level were removed because they are now the Docs children. Verified at 1440/820 in both themes: children sit 2 px under the trigger inside the rail, 0 fixed-positioned nodes, no overflow, AA contrast, suite 16/16.

## T7 — Cierre de avisos acumulados
User request: remove the repetitive Docs button from the home page and review every unresolved advisory.
- S23: `Views/Home/Index.cshtml` no longer offers a Docs action, because the rail already exposes documentation.
- S24: The listing search matches only the data columns it promises (name, value/result, state), not action labels.
- S25: Filter status and empty-state wording use the noun the page actually uses, consistently before and after filtering.
- S26: The `.maint-empty--filter` rule applies the emphasis it declares.
- S27: The search scaffold lives in one shared partial instead of five copies.
- S28: The seed logs only what it did, and a user that already exists but lacks the Administrator role gets it assigned on the next start.
- Deferred with reasons: nested projection duplication in `MobileSuitResponseMapping` and shape coverage for the other modules; both need their own unit and touch reviewed mapping code.

### Tasks
- T7.1 [S23-S28] Apply the six fixes with a test for the role-assignment path. Route: delegated writer. Status: in progress. Commit: pending.
- L24: T7.1 done. Home no longer offers the Docs action; the listing search reads only the marked data cells with a whole-row fallback, so action labels no longer match; each page states its noun once and the status, label and empty state share it; the `.maint-empty--filter` cascade now applies its left-edge emphasis; the search scaffold lives in `Views/Shared/_ListSearch.cshtml` used by the five listings; and the seed logs what it actually did and restores a missing Administrator assignment idempotently. Verified: "edit"/"pause"/"resume" match 0 rows on all five listings while promised columns still match, the no-match panel shows, clearing restores rows, no console errors, `.maint-empty--filter` computes `--gw-line-2` on the left edge only, and `AdministratorRoleSeedTests` was RED before the seed fix (assignment not restored) and green after. Suite 18/18 fresh and 18/18 on the restored copy.
- L25: Deferred on purpose, with reasons: `MobileSuitResponseMapping` still duplicates nested projections that exist in their own response types, and only the users payload has a shape test — both touch mapping code that was already reviewed and deserve their own unit.
