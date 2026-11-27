# FakeGundamWikiAPI

**FakeGundamWikiAPI** es una API ficticia de prueba que simula ser una réplica de Gundam Wiki. Esta aplicación está desarrollada utilizando .NET Core y proporciona datos de prueba para propósitos de desarrollo y prueba.

## Requisitos

Asegúrate de tener instaladas las siguientes herramientas antes de comenzar:

- .NET 10 SDK: https://dotnet.microsoft.com/download

El repositorio incluye un `global.json` que fija la versión del SDK; instalar una versión compatible de la línea 10.


## Instalación y Ejecución

1. Clona este repositorio en tu maquina local: 
```bash
git clone https://github.com/dcaceresc/FakeGundamWikiAPI.git
```
2. Navega al directorio del proyecto:
```bash
cd fakegundamwikiapi
```
3. Ejecuta la aplicación
```bash
dotnet run
```


## Pruebas

La suite de integración arranca la aplicación con una base SQLite temporal y verifica los contratos HTTP actuales:

```bash
# Restaura la herramienta dotnet-ef fijada en .config/dotnet-tools.json
dotnet tool restore

dotnet test --configuration Release
```

Consulta `docs/net10-baseline.md` para el procedimiento de respaldo de SQLite y la comprobación de recuperación.

## EndPoints Disponibles

Consulta la documentación interna de la API para obtener más detalles sobre los parámetros y la estructura de los datos.


## Uso en Desarrollo

Esta API está diseñada para ser utilizada en entornos de desarrollo y pruebas. Puedes modificar los datos ficticios y agregar nuevas rutas según sea necesario para adaptarla a tus necesidades de desarrollo.

## Contribuciones

¡Las contribuciones son bienvenidas! Si encuentras algún problema o tienes ideas para mejorar la API, no dudes en abrir un problema o enviar un pull request.

## Licencia

Este proyecto se distribuye bajo la licencia [MIT](LICENSE).