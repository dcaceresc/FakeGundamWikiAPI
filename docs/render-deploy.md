# Despliegue en Render

La aplicación se despliega como **Render Web Service** con runtime **Docker**. El Blueprint `render.yaml` de la raíz declara el servicio, el health check y las variables de entorno.

## Requisitos que impone Render

| Requisito | Cómo lo cumple este repositorio |
|---|---|
| Escuchar en `0.0.0.0` | El `ENTRYPOINT` del `Dockerfile` arranca con `--urls http://0.0.0.0:${PORT:-10000}` |
| Puerto en la variable `PORT` | Se usa `PORT` con valor por defecto `10000`; Render la inyecta |
| TLS terminado en su proxy | `UseForwardedHeaders` procesa `X-Forwarded-Proto` antes de `UseHttpsRedirection` y `UseHsts` |
| Health check por HTTP | `GET /health` responde `200 {"status":"ok"}` sin autenticación |
| `.dockerignore` y contexto en la raíz | El archivo excluye `artifacts/`, `bin/`, `obj/` y `tests/` |

## Variables de entorno

Las variables anidadas de ASP.NET Core usan `__` como separador.

| Variable | Obligatoria | Contenido |
|---|---|---|
| `Jwt__Key` | Sí | Clave de firma; marcada `sync: false` en el Blueprint, se define en el panel de Render |
| `Jwt__Issuer` | Sí | Emisor esperado por la validación del token |
| `Jwt__Audience` | Sí | Audiencia esperada |
| `Jwt__ExpirationTime` | Sí | Minutos de vigencia del token de acceso |
| `ASPNETCORE_ENVIRONMENT` | No | `Production` |
| `ConnectionStrings__FakeGundamWikiAPI` | Solo con disco | `Data Source=/data/FakeGundamWikiAPI.db` |
| `Seed__AdminUserName` | No | Nombre del administrador inicial; por defecto `admin` |
| `Seed__AdminPassword` | Sí, para tener administrador | Contraseña inicial del administrador; el sembrado de demostración solo existe en Development |

`PORT` la inyecta Render; no se declara en el Blueprint.

## Datos: instancia Free frente a instancia con disco

Este proyecto es una demostración de portafolio: se acepta que la base se pierda y se vuelva a sembrar, así que el Blueprint fija `plan: free`.

En una instancia **Free** el sistema de archivos es **efímero**: Render no permite discos persistentes, y cualquier cambio local se pierde al redesplegar, reiniciar o cuando el servicio se apaga por inactividad (15 minutos sin tráfico, con arranque posterior de alrededor de un minuto). La base SQLite se crea de nuevo y el sembrado inicial repone los datos de fábrica en cada arranque.

En una instancia **de pago** se puede montar un disco:

1. Añadir al servicio un disco con `mountPath: /data`.
2. Definir `ConnectionStrings__FakeGundamWikiAPI` como `Data Source=/data/FakeGundamWikiAPI.db`.

El bloque comentado de `render.yaml` muestra ambas líneas. Un disco solo puede montarse en una instancia de un servicio, así que la aplicación no debe escalar horizontalmente con SQLite.

## Pasos para publicar

1. Subir la rama con estos cambios al repositorio de Git que Render observa.
2. En Render: **New > Blueprint**, seleccionar el repositorio y confirmar `render.yaml`.
3. Definir `Jwt__Key` en el panel cuando el Blueprint lo solicite (`sync: false`).
4. Esperar el despliegue y comprobar `https://<servicio>.onrender.com/health`.
5. Verificar el documento OpenAPI en `/openapi/v1.json` y la interfaz en `/scalar/v1`.

## Qué no está verificado aquí

- La construcción real de la imagen no se ejecutó en este entorno por permisos del socket de Docker; el `ENTRYPOINT` se reprodujo con el resultado publicado y `PORT` tomó los valores 10000 y 10001.
- El primer despliegue en Render debe revisarse en sus registros.

## Advertencia de seguridad

`appsettings.json` contiene una `Jwt:Key` versionada. En Render la variable `Jwt__Key` la reemplaza, pero la clave del repositorio es pública: cualquiera que lea el código puede firmar tokens válidos contra un entorno que siga usando ese valor. Conviene rotarla y dejar de versionarla.
