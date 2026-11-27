# .NET 10 migration — T1 baseline
Scope: establish the .NET 8 reference only; do not migrate frameworks or fix existing application behavior.
Delivery: ask-on-risk; forecast ~350 authored lines, one local work-unit commit after verification. Memory mirror unavailable (no memory tools).

## Specs
- S1: "haz un plan para actualizar a net 10"; "comienza T1"; confirmation: "Sí, toda la fase 1". Phase 1: "Registrar compilación, rutas, respuestas JSON y comportamiento de autenticación actuales."
- S2: "Añadir pruebas de integración para consultas, CRUD, login, renovación de tokens y administración MVC." "Usar una copia aislada de SQLite: el arranque ejecuta migraciones automáticamente."
- S3: "Respaldar `FakeGundamWikiAPI.db` y comprobar su recuperación."

## Tasks
- T1.1 [S1,S3] Establish .NET 8 build and verified, private SQLite backup. Route: inline. Status: done. Commit: pending.
- T1.2 [S1,S2] Add isolated HTTP integration characterization tests without changing application behavior. Route: inline. Status: done. Commit: pending.
- T1.3 [S1-S3] Document evidence and run applicable checks, independent verification and native assessment; commit verified work unit. Route: inline + verifier (Risk: item 5, test dependencies and build item exclusions). Status: in progress. Commit: pending.

## Log
- L1: User: "haz un plan para actualizar a net 10".
- L2: User: "comienza T1". Clarification answered: "Sí, toda la fase 1" (register behavior, isolated tests, SQLite backup).
- L3: Read-only explorer mapped auth/CRUD/MVC and startup migrations. Only SDKs/runtimes 10 and 11 are installed. Do not use roll-forward as a .NET 8 baseline. Existing seed user has malformed password/role setup; tests will provision a synthetic fixture, not fix production.
- L5: Local SDK 8.0.428/runtime 8.0.34 installed under ignored artifacts/dotnet8. Unchanged Release build passed (0 errors; 6 warnings across build/restore for three existing AutoMapper high-severity advisories). SQLite Online Backup and isolated restoration passed integrity_check, schema/count comparison and full logical dump equality; 17 tables. Private evidence: artifacts/backups/20261127T025722Z/verification.json. gentle-ai executable is unavailable (exit 127); use native facade assessment, do not infer review state.
- L6: First characterization run passed unchanged application behavior: 7/7 tests, 0 skipped, exit 0. Evidence artifacts/baseline-tests.log and artifacts/test-results/baseline.trx. Test project references the application via public Universe anchor, so no production entrypoint edits are needed. Web project excludes tests/** and artifacts/** from SDK globs; test-only dependencies added. Risk: item 5 (build exclusions and test dependency integration). No security/production logic changes.
- L4: Working tree initially clean on master. No memory tools available; this file is the durable record. Backups/runtime/logs must remain ignored and local. No test-first RED is meaningful for characterization without a requested behavior change; tests must observe the unchanged app. A failed characterization/setup is not a product RED.
