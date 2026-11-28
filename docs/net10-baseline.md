# Referencia de comportamiento (línea base T1, ejecutada en .NET 10)

Estas pruebas se escribieron contra .NET 8 para fijar el comportamiento y siguen ejecutándose sin cambios en .NET 10. Las pruebas HTTP usan SQLite temporal, migraciones reales, JWT y cookies reales; no deben ejecutarse contra la base del repositorio.

## Ejecutar las pruebas

Requiere el SDK .NET 10 que fija `global.json`. La suite se validó por última vez con SDK 10.0.403.

```bash
dotnet tool restore
dotnet test FakeGundamWikiAPI.sln --configuration Release
```

Cada prueba crea su propia base y claves de protección de datos en un directorio temporal que elimina al finalizar. Los usuarios sintéticos se preparan con EF; las comprobaciones de comportamiento se realizan por HTTP. No hay sustitutos de autenticación. Las instancias se ejecutan secuencialmente porque `SiteConfig` es estático.

Para comprobar el arranque y las rutas sobre una restauración existente:

```bash
BASELINE_RECOVERY_DB="$PWD/artifacts/backups/20261127T025722Z/recovery-check.db" \
  dotnet test FakeGundamWikiAPI.sln --configuration Release --no-restore
```

La variable es opcional. La suite copia ese archivo a una base temporal exclusiva antes del arranque; nunca abre el archivo suministrado para escritura.

## Sembrado del administrador

El arranque aplica las migraciones y luego siembra el rol `Administrator`, la configuración del sitio (`SiteStatus`, `SiteURL`) y —según el entorno— una cuenta de administrador. La contraseña se guarda siempre con el mismo hash PBKDF2 en Base64 que produce `AuthenticationService.HashPassword`, nunca en claro, y la cuenta recibe el rol `Administrator`. Una base recién creada permite iniciar sesión tanto en `POST /api/auth/login` como en el formulario MVC `POST /Security/Account` (que exige la cookie de antiforgery del formulario de `/admin`).

| Entorno | Cuenta sembrada |
|---|---|
| `Development` | `admin` / `admin123` (credenciales de demostración documentadas; solo para la base local, salvo que se defina `Seed:AdminPassword`, que tiene prioridad) |
| Cualquier otro, con `Seed:AdminPassword` | `Seed:AdminUserName` (por defecto `admin`) con la contraseña configurada |
| Cualquier otro, sin `Seed:AdminPassword` | Ninguna cuenta; tampoco se reutiliza la credencial de demostración |

Variables de configuración del sembrado:

| Clave | Variable de entorno | Obligatoria | Efecto |
|---|---|---|---|
| `Seed:AdminUserName` | `Seed__AdminUserName` | No | Nombre de la cuenta sembrada fuera de `Development`; por defecto `admin` |
| `Seed:AdminPassword` | `Seed__AdminPassword` | Fuera de `Development` | Sin ella no se crea administrador; con ella se siembra la cuenta y esa contraseña |

El nombre del entorno lo determina `ASPNETCORE_ENVIRONMENT`. Los perfiles de `Properties/launchSettings.json` usan `Development`; el contenedor de `Dockerfile` y `render.yaml` usan `Production`.

Un despliegue público no debe llevar credenciales conocidas: `render.yaml` no define `Seed__AdminPassword`, así que una instancia en `Production` sin esa variable no crea administrador alguno. Para tener uno hay que declararla como secreto (por ejemplo `sync: false` en el Blueprint o la sección *Environment* del servicio). El sembrado no reescribe cuentas existentes: si la base ya contiene la cuenta, se conserva tal cual. La contraseña nunca se escribe en los registros; solo se registra el nombre de la cuenta sembrada o el motivo por el que no se sembró.

En el plan gratuito de Render no hay disco: la instancia se apaga tras 15 minutos sin tráfico y pierde los archivos locales en cada cold start, reinicio o redespliegue. Por eso la base SQLite se crea y se vuelve a sembrar en cada arranque en frío, y una instancia gratuita en `Production` sin `Seed__AdminPassword` se queda sin administrador en cada arranque; si se configura, las credenciales también se recrean en cada cold start.

## Contratos caracterizados

| Área | Comportamiento que debe conservarse |
|---|---|
| Universos | JWT obligatorio; consultas JSON; inexistente devuelve 404; creación devuelve 201 y `Location` relativo |
| Escritura | Actualización y auditoría; ID discordante devuelve 400 con el mensaje actual y no modifica la consulta ni el listado |
| Eliminación | DELETE alterna `isActive`, devuelve 204 y no elimina la entidad; el listado incluye inactivos |
| Login API | Éxito devuelve `accessToken` y `refreshTokenValue`; usuario desconocido 404, contraseña incorrecta 401 |
| Renovación | Éxito devuelve `accessToken` y `refreshToken`; reutilizar un token ya usado revoca todos los refresh tokens del usuario, incluidos los de otra sesión de login |
| Administración MVC | Anónimo redirige a `/Admin`; formulario requiere antiforgery; login emite cookie; el JWT no se prueba contra las vistas MVC |
| Documentación | Documento OpenAPI servido con rutas de autenticación/universos y esquema Bearer (`type: http`, `scheme: Bearer`, `bearerFormat: JWT`) en el requisito global; interfaz de Scalar en `/scalar/v1` |
| Recuperación | Una copia restaurada sirve exactamente las filas de universo que contenía antes de arrancar |
| Sembrado | Base nueva en `Development`: `admin`/`admin123` autentica por API y por el formulario MVC con el rol `Administrator`; en `Production` sin `Seed__AdminPassword` el login de esa cuenta devuelve 404; con la configuración provista autentica la cuenta configurada y no la de demostración |

Las fechas, IDs y tokens variables no se comparan literalmente. La suite comprueba forma, identidad y efectos observables. Universos representa el flujo CRUD; no es cobertura exhaustiva de todos los módulos ni de todas las ramas de autenticación, y la documentación solo se comprueba en esas rutas.

## Respaldo y recuperación

Se utilizó SQLite Online Backup API con origen de solo lectura, no una copia directa de un archivo potencialmente activo. Archivos locales privados, excluidos de Git:

- `artifacts/backups/20261127T025722Z/FakeGundamWikiAPI.db`
- `artifacts/backups/20261127T025722Z/recovery-check.db`
- `artifacts/backups/20261127T025722Z/verification.json`
- `artifacts/backups/20261127T025722Z/verification-recheck.json`

El respaldo y la restauración pasaron `PRAGMA integrity_check`; se compararon esquema, conteos de las 17 tablas y el volcado lógico completo de respaldo/restauración. SHA-256 del respaldo: `63c0cf70309b594c06b2503f02fe3ac1a5e10db3758eabac3327b0504ac50c90`. La comprobación posterior registra además el SHA-256 de la base original (`7d54ce5b…d4758`) y confirma que coincide con `HEAD`: la base del repositorio no cambió.

La comprobación de recuperación de la suite compara las filas de universo servidas por HTTP con las leídas de la copia antes de arrancar. Sin `BASELINE_RECOVERY_DB`, la base se migra vacía y la comprobación exige una lista vacía; con la variable, exige exactamente los nombres contenidos en la copia.

Para generar otro respaldo consistente en un destino nuevo, sin sobrescribir el original:

```bash
mkdir -m 700 -p artifacts/backups
python3 - <<'PY'
import pathlib, sqlite3, tempfile, os
source = pathlib.Path('FakeGundamWikiAPI.db').resolve()
directory = pathlib.Path(tempfile.mkdtemp(prefix='baseline-', dir='artifacts/backups'))
backup, restored = directory / 'backup.db', directory / 'restored.db'
with sqlite3.connect(source.as_uri() + '?mode=ro', uri=True) as src, sqlite3.connect(backup) as dst:
    src.backup(dst)
    assert dst.execute('PRAGMA integrity_check').fetchall() == [('ok',)]
with sqlite3.connect(backup) as src, sqlite3.connect(restored) as dst:
    src.backup(dst)
    assert dst.execute('PRAGMA integrity_check').fetchall() == [('ok',)]
    assert list(src.iterdump()) == list(dst.iterdump())
for path in (backup, restored):
    os.chmod(path, 0o600)
print(directory)
PY
```

No se restauró sobre el original. Estos archivos contienen datos de la aplicación: mantenerlos privados. Un respaldo local no protege frente a pérdida del disco; copiarlo fuera de esta máquina o desplegarlo requiere una decisión aparte.

## Hallazgos previos, fuera del alcance de T1

- La compilación original (T1) pasó con cero errores y seis advertencias NU1903 (tres avisos repetidos entre restauración y compilación) sobre AutoMapper 14.0.0: [GHSA-6vhm-j9h7-f9gh](https://github.com/advisories/GHSA-6vhm-j9h7-f9gh), [GHSA-gpwp-5797-mjff](https://github.com/advisories/GHSA-gpwp-5797-mjff), [GHSA-rvv3-g6hj-g44x](https://github.com/advisories/GHSA-rvv3-g6hj-g44x). Sigue pendiente: AutoMapper 15 y posteriores usan RPL 1.5.
- La cuenta sembrada presentaba una inconsistencia de contraseña/rol en `ApplicationDbContextInitialiser`; la suite preparaba una cuenta independiente. Se corrigió: la contraseña se guarda con hash PBKDF2 y la cuenta recibe el rol `Administrator` (ver «Sembrado del administrador»).
- No se actualizaron migraciones de datos. La solución y la aplicación ya apuntan a .NET 10; la verificación del contenedor quedó pendiente por permisos del socket de Docker.

Los resultados y limitaciones finales de T1 se registran en `odd/tasks/net10-baseline.md`.
