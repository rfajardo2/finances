# Finances Platform

SaaS de finanzas personales/familiares: control de ingresos y gastos (puntuales y recurrentes), dashboard, reportes, calendario de movimientos y checklist de cumplimiento. Backend en .NET 8 (Clean Architecture) + SQL Server, frontend Angular 19, con empaquetado Android vía Capacitor.

Para reglas de trabajo con agentes de IA y desarrolladores, ver [AGENTS.md](AGENTS.md). Para arquitectura y modelo de datos en detalle, ver [docs/](docs/).

## Estructura

- `backend/Finances.Api` — Web API .NET 8 (controllers, middleware, `Program.cs`)
- `backend/Finances.Application` — contratos, interfaces y DTOs
- `backend/Finances.Domain` — entidades y enums (sin dependencias externas)
- `backend/Finances.Infrastructure` — EF Core, seguridad (JWT/BCrypt), repositorios y servicios
- `frontend` — Angular 19 (web) + Capacitor (Android)
- `database/` — scripts SQL Server: `init.sql` (esquema base) + parches idempotentes
- `docs/` — arquitectura y base de datos en detalle

## Requisitos

- .NET SDK 8.0.101+ (fijado en [global.json](global.json))
- Node.js 18+ y npm (Angular 19 / Capacitor 7)
- SQL Server accesible (local o remoto) para persistencia
- Android Studio / JDK, solo si vas a compilar la app Android

## Configuración

`backend/Finances.Api/appsettings.json` solo tiene placeholders (`SET_VIA_USER_SECRETS_OR_ENV_VAR`) para `ConnectionStrings:DefaultConnection` y `Jwt:Key` — los valores reales nunca se comitean. Configúralos localmente con `dotnet user-secrets` (ya inicializado en el proyecto):

```bash
cd backend/Finances.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=<host>;Initial Catalog=FinancesPlatformDb;User ID=<user>;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True"
dotnet user-secrets set "Jwt:Key" "<clave-secreta-de-firma>"
```

En otros entornos (staging/producción) usa variables de entorno (`ConnectionStrings__DefaultConnection`, `Jwt__Key`) en vez de `appsettings.json`.

El frontend lee la URL de la API desde `frontend/src/environments/environment.ts` (`apiUrl`, por defecto `http://localhost:5207/api`). También se puede apuntar a otra URL en runtime desde la pantalla de cuenta de la app (útil para tunelar con ngrok en desarrollo).

## Instalación y ejecución

### Backend

```bash
dotnet restore .\FinancesPlatform.sln
dotnet run --project .\backend\Finances.Api\Finances.Api.csproj
```

Swagger disponible en `http://localhost:<puerto>/swagger`.

### Frontend

```bash
cd frontend
npm install
npm start
```

App disponible en `http://localhost:4200`.

### Base de datos (SQL Server)

1. Ejecuta `database/init.sql` para crear la base de datos y el esquema completo.
2. Ejecuta, en orden, `database/patch-income-recurrence.sql` y `database/schema-sync-fase1.sql` (parches idempotentes sobre `RecurrenceRules` y catálogos — ver [docs/database.md](docs/database.md)).
3. Ajusta `ConnectionStrings:DefaultConnection` en `appsettings.json` apuntando a tu instancia.

No hay migraciones de Entity Framework: el esquema se versiona a mano en `database/*.sql`.

## Compilación (build)

```bash
dotnet build .\FinancesPlatform.sln
```

```bash
cd frontend
npm run build
```

### App Android (Capacitor)

```bash
cd frontend
npm run android:sync   # build Angular + cap sync android
npm run android:open   # abre el proyecto en Android Studio
npm run android:apk    # build + assembleDebug (requiere Android SDK/Gradle)
```

## Pruebas

- **Backend**: no hay proyecto de tests en la solución actualmente.
- **Frontend**: no hay specs (`*.spec.ts`) ni `karma`/`jasmine-core` instalados; el script `npm test` no funciona tal cual está hoy.

## Comandos principales

| Comando | Dónde | Qué hace |
|---|---|---|
| `dotnet restore .\FinancesPlatform.sln` | raíz | Restaura paquetes NuGet |
| `dotnet build .\FinancesPlatform.sln` | raíz | Compila los 4 proyectos .NET |
| `dotnet run --project .\backend\Finances.Api\Finances.Api.csproj` | raíz | Levanta la API |
| `npm install` | `frontend/` | Instala dependencias Angular |
| `npm start` | `frontend/` | Levanta el dev server Angular |
| `npm run build` | `frontend/` | Build de producción Angular |

## Documentación adicional

- [AGENTS.md](AGENTS.md) — reglas de trabajo, convenciones y advertencias de seguridad para cualquier agente o dev
- [docs/architecture.md](docs/architecture.md) — arquitectura general y decisiones técnicas
- [docs/database.md](docs/database.md) — modelo de datos y convención de parches SQL
