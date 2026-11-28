# Migración a .NET 10
Scope: move the application and its characterization suite from net8.0 to net10.0 without changing observable API, auth or data behavior.

## Specs
- S1: "haz un plan para actualizar a net 10".
- S2: Phase 2 del plan aprobado: "Cambiar `net8.0` por `net10.0`", "Actualizar JWT Bearer y los paquetes EF Core a versiones estables compatibles de la línea 10.0.x", "Alinear la herramienta EF", "Revisar compatibilidad y vulnerabilidades de Carter, Swashbuckle y los paquetes IdentityModel", "Añadir `global.json` para seleccionar explícitamente el SDK 10".
- S3: Phase 3 del plan: "Ajustar `Program.cs` únicamente donde sea necesario", "Mantener rutas, contratos JSON y permisos existentes".
- S4: Criterio de aceptación: "Restauración, compilación Release, pruebas y publicación correctas"; "Autenticación y autorización sin cambios involuntarios".
- S5: Phase 5: imágenes del `Dockerfile` a .NET 10 y actualización del `README.md`.

## Tasks
- T2.1 [S2] Pin SDK, move both projects to net10.0 and update the non-AutoMapper packages and the EF tool. Route: inline. Status: done. Commit: 231398a.
- T2.2 [S3] Adapt Program.cs/OpenAPI code to the new package APIs without changing routes or contracts. Route: inline. Status: done. Commit: 231398a.
- T2.3 [S4] Run the characterization suite on .NET 10 and confirm 8/8 unchanged. Route: inline. Status: done. Commit: 231398a.
- T2.4 [S5] Update Dockerfile and README, verify publish and container build. Route: inline. Status: done with one gap: publish probed, container build blocked by Docker socket permissions. Commit: ed3ec2e, 9f7bcd3.

## Log
- L1: User: "continua", after the T1 close proposed T2.
- L2: Available stable lines checked: EF Core, JwtBearer and dotnet-ef 10.0.15; Carter 10.0.0 (net10.0 only); Swashbuckle 10.3.1 (net8/9/10); IdentityModel 8.23.0. AutoMapper 15+ moved to RPL 1.5, so it is a separate licensing decision and stays at 14.0.0 until the user chooses.
- L3: The .NET 8 baseline from T1 stays as the reference; after T2 the same suite must pass on .NET 10. Tests are not rewritten to fit the upgrade unless the framework forces a contract change, which must then be reported.
- L4: Verified on .NET 10: restore, Release build 0 errors, suite 8/8 fresh and 8/8 on the restored copy, unchanged tests. Published output probed: swagger 200, anon API 401, admin login 200, no startup errors. Carter 10.0.0 marks CarterModule obsolete across the 9 modules; kept as-is (compiles) and recorded as follow-up instead of widening this migration. Docker image build could not run: docker socket permission denied, so the Dockerfile and .dockerignore changes are unverified at runtime while the same publish path was verified locally.
- L5: Slice grows past ~400 lines again; the delivery shape stays undecided until the user asks to publish.
- L6: Independent verification found two blockers, both fixed with a regression test first. B2: `OpenApiSecuritySchemeReference("Bearer")` without the host document made the served requirement `[{}]`; the new test failed (RED), then passed after passing the document. B1: `dotnet restore` without arguments picked the solution while `.dockerignore` excluded `tests/`, so the image would fail; restore now targets the web project and a simulated build context restores with exit 0. Also fixed a mojibake comment introduced in Program.cs. Suite: 9/9 fresh and 9/9 restored. Verified gap unchanged: no real `docker build` (socket permission denied). Advisories kept as follow-up: CarterModule obsolete (9 warnings), SYSLIB0060 in AuthenticationService, xUnit1031 in the suite, transitive FluentValidation 11->12 major bump.
- L7: Review advisories resolved with evidence. R3-001: the pinned `dotnet/sdk:10.0` digest ships SDK 10.0.404 (config `DOTNET_SDK_VERSION`), same feature band as the `global.json` minimum 10.0.403, so `rollForward: latestFeature` is satisfied inside the image. R3-002: no application code references FluentValidation (0 matches), so the transitive 11->12 bump has no validation surface here. Phase 4: `dotnet ef migrations has-pending-model-changes` reports no changes on net10; the suite already proves migrations on an empty database and on the restored copy. Remaining verified gap: a real `docker build` cannot run (Docker socket owned by root:docker and this user is not in the docker group).

## T3 — remove AutoMapper
User decision: "quita automapper". Replace AutoMapper with explicit mapping code and add no replacement library.
- S6: The JSON shapes produced today must not change; the pinned suite and the documented contracts stay green without editing assertions.
- S7: `ProjectTo` projections must keep translating to SQL: no client-side-only evaluation fallback that changes query behavior or triggers EF warnings.
- S8: AutoMapper must disappear from the project file, GlobalUsings, Program.cs and every mapping/response type, and the three NU1903 advisories must disappear with it.

### Tasks
- T3.1 [S6,S7,S8] Replace profiles and `IMapper`/`ProjectTo` usages with explicit mapping and `Select` projections across Modules, Areas and Controllers. Route: delegated writer. Status: done. Commit: 3c6ee63.
- T3.2 [S6,S7,S8] Verify: Release build with no AutoMapper references and no NU1903, suite 9/9 fresh and 9/9 restored, plus a response-shape diff against the current output. Route: inline + verifier. Status: pending. Commit: pending.

## T4 — replace Swagger with Scalar
User decision: "remplaza swagger con scalar".
- S9: The API documentation switches from Swashbuckle/Swagger UI to the built-in OpenAPI document plus the Scalar UI, keeping a Bearer security definition. Swashbuckle leaves the project.
- S10: The characterization tests describe the new documentation surface (document path and UI route) instead of the removed one; every other pinned contract stays untouched.

### Tasks
- T4.1 [S9] Swap packages, register the OpenAPI document with the Bearer scheme and map Scalar. Route: inline. Status: done. Commit: 4deaf07.
- T4.2 [S10] Update the documentation tests to the new routes and verify build, suite and served output. Route: inline. Status: done. Commit: 4deaf07.
- L8: T4.1 implemented inline: Swashbuckle removed, `AddOpenApi` with a document transformer that defines the Bearer scheme and the global requirement, `MapOpenApi()` and `MapScalarApiReference()`; Release build green. Tests still describe the removed Swagger routes, so T4.2 is the next unit.
- L9: T4.2 completed: the two Swagger tests became `OpenApiDocumentRequiresBearerAndKeepsItsApiPaths` and `ScalarUiServesHtml`, discovered by probing the running app (`/openapi/v1.json` 200 JSON, `/scalar/v1` 200 HTML, `/swagger/v1/swagger.json` 404). RED was observed on the old route before the edit. Parent spot check: Release build 0 errors/12 pre-existing warnings, suite 9/9 fresh and 9/9 restored. No source reference to Swagger remains in tests/; docs updated. Commit 4deaf07.

- L10: The first correction removed the always-null `Password` member, and the successor lineage rejected that as a contract change: the baseline JSON always carried `password` with a null value. Correction now restores the member with an explicit comment that it must never be populated, and the test asserts the key exists, is null and that `hashPassword` never appears.
- L11: The successor lineage review closed approved (review-dcbd4433c2e01b17, authority burned) after the targeted validator accepted the correction. Suite 10/10 fresh and 10/10 on the restored copy; Release build 0 errors.
- L12: Open follow-ups from the advisories, not blocking: (a) MobileSuitResponseMapping duplicates nested projections that exist in their own response types; (b) only the users payload is pinned by a shape test, so the other new projections rely on the differential capture in /tmp; (c) a real `docker build` remains unverified (Docker socket permissions).

## T5 — Carter modernisation
User instruction: "solo actualiza carter" (BuscaTuGunpla also uses Carter, so no endpoint style is ported from it).
- S11: Carter stays at the newest version that supports net10.0 (11.0.0 targets net11.0 only), and the obsolete `CarterModule` base class is replaced by `ICarterModule` so the nine CS0618 warnings disappear.
- S12: Routes, prefixes, authorization requirements and handlers keep working: the suite stays green and the served OpenAPI document keeps the same paths.

### Tasks
- T5.1 [S11] Migrate the nine modules to `ICarterModule`, keeping each route prefix explicit. Route: delegated writer. Status: done. Commit: 3c6ee63.
- T5.2 [S12] Verify build without CS0618, suite green and OpenAPI paths unchanged. Route: inline. Status: pending. Commit: pending.
- L13: Carter stays at 10.0.0 because 11.0.0 targets net11.0 only. The nine modules now implement `ICarterModule`, removing the nine CS0618 warnings; `AuthModule` maps `api/auth` explicitly. Verified: 0 CS0618, Release build 0 errors, suite 10/10 fresh and 10/10 restored, served OpenAPI paths identical (18) and a 15-probe live differential with no differences.
- L14: The tracked `FakeGundamWikiAPI.db` gained an `__EFMigrationsLock` table because EF Core 10 creates it when the app runs against the repository database; data and migration history are identical. Left out of this commit; awaiting the user's decision to restore it from HEAD or keep it.
- L15: The user chose to restore the tracked database from HEAD; `FakeGundamWikiAPI.db` matches HEAD again (sha 7d54ce5b) and the worktree is clean.
- L16: Carter candidate review closed approved (review-101c2a5160dc6032, authority burned), no findings. Also diagnosed the local HTTPS issue: the running instance exported `ASPNETCORE_URLS=http://localhost:5062`, which overrides the launch profile's applicationUrl; the flag is `--launch-profile`, and the dev certificate exists but is untrusted.

## T6 — Render deployment readiness
User request: "quiero que recibes lo necesasario que pide onrender para publicar". Verified Render facts: the service must bind 0.0.0.0 on the port in `PORT` (default 10000); TLS terminates at Render's proxy; `.dockerignore` and the repo root build context are honored; health checks default to a TCP probe but accept an HTTP path; Free web services cannot attach a persistent disk and lose local files on redeploy, restart or idle spin-down.
- S13: The container honors `PORT`, defaults to 10000 and binds 0.0.0.0, so a deploy starts without port detection guesswork.
- S14: A `render.yaml` Blueprint declares the Docker web service, the health check path and the configuration variables, with secrets marked `sync: false`.
- S15: `/health` answers 200 without authentication, so the HTTP health check reflects application readiness, not a login page.
- S16: Forwarded proxy headers are honored so `UseHttpsRedirection`/`UseHsts` do not fight Render's TLS termination.
- S17: A deployment note documents the required variables, the Free-tier data caveat and the paid disk path for SQLite.

### Tasks
- T6.1 [S13-S16] Implement port binding, health endpoint, forwarded headers and the Blueprint. Route: delegated writer. Status: done. Commit: 3c6ee63.
- T6.2 [S17] Document the deployment steps and caveats. Route: inline. Status: done. Commit: 3c6ee63.
- L17: T6.1 done by a delegated writer: Dockerfile entrypoint honors `PORT` (default 10000, binds 0.0.0.0), `Program.cs` applies `UseForwardedHeaders` before HSTS/redirect and maps an anonymous `GET /health`, `render.yaml` declares the Docker service with `healthCheckPath: /health` and the Jwt variables (`Jwt__Key` as `sync: false`), plus a commented paid-disk block. New `RenderDeploymentTests` failed first (404 on /health, redirect without forwarded proto) and pass after the change. Parent spot check: build 0 errors, suite 12/12 fresh and 12/12 on the restored copy.
- L18: T6.2: `docs/render-deploy.md` documents the platform requirements, the environment variables, the Free-tier data caveat and the paid disk path. `docker-compose.yaml` was realigned to the new container port (3000:10000 with PORT=10000) because the previous 3000:8080 mapping no longer matched.
- L19: Open security item for the user: `appsettings.json` still versions a `Jwt:Key`. Render overrides it through `Jwt__Key`, but the repository value is public and must be rotated, not merely overridden.
- L20: The Render candidate was approved (review-9a7240e2e137418e, authority burned) with six advisories. Applied now: the disk filename is consistent between the guide and the Blueprint (`/data/FakeGundamWikiAPI.db`), and the T6 task statuses match the log. Left as decisions: clearing KnownIPNetworks trusts X-Forwarded-* from any client when the container is published directly, and `/health` is a static liveness probe that does not check the database.
- L21: The user accepted losing the database: the projects are portfolio demos. `render.yaml` now pins `plan: free` (0.1 CPU / 512 MB, idle spin-down) and the disk block is documented as unused, with the cold-start reseed as intended behavior. `docs/render-deploy.md` records the decision.
- L22: Added `autoDeployTrigger: commit` to the Blueprint so every push to the tracked branch (master) redeploys; Render applies this by default for new services, but the explicit field makes the behaviour reviewable. The `branch` field stays implicit so the service follows the Blueprint's branch.
