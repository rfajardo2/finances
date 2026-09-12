# AGENTS.md — Finances Platform

Instrucciones para cualquier agente de IA (Claude, Codex, ChatGPT, Copilot, Cursor, etc.) o desarrollador humano que trabaje en este repositorio. Léelo completo antes de tocar código. Complementa a [README.md](README.md) y a [docs/](docs/); este archivo es la fuente principal de reglas de trabajo, esos otros son la fuente principal de conocimiento del dominio.

## Project Overview

Finances Platform es un SaaS de finanzas personales/familiares: ingresos, gastos, recurrencias, dashboard, reportes, calendario y checklist de cumplimiento. Backend en .NET 8 (Clean Architecture) + SQL Server, frontend Angular 19, con una app Android empaquetada vía Capacitor. Es un proyecto en desarrollo activo (Fase 0/1 según [docs/architecture.md](docs/architecture.md)), sin usuarios en producción todavía.

## Architecture

- **Backend**: Clean Architecture en 4 proyectos .NET 8 (`backend/`): `Finances.Domain` (entidades/enums, sin dependencias) → `Finances.Application` (DTOs e interfaces) → `Finances.Infrastructure` (EF Core, repositorios, servicios, seguridad JWT) → `Finances.Api` (controllers ASP.NET Core Web API). Auth JWT Bearer + roles (`Administrator`/`PrimaryUser`/`AssociatedUser`), aislamiento de datos por `UserId` aplicado a mano en cada repositorio (no hay global query filters de EF).
- **Frontend**: Angular 19 con NgModules (no standalone), estructurado en `core/` (servicios, guard, interceptor, modelos compartidos), `layout/` (shell autenticado) y `features/<módulo>/pages/` (una página por feature: auth, dashboard, account, categories, incomes, expenses, reports, calendar, checklist, settings). Sin librería de estado (RxJS + servicios simples) ni librería de UI (SCSS puro con variables CSS para tema claro/oscuro).
- **Base de datos**: SQL Server, esquema definido en scripts SQL versionados a mano en `database/` (no hay EF Core Migrations). Ver [docs/database.md](docs/database.md).
- **Mobile**: la misma app Angular se empaqueta como Android nativo vía Capacitor (`frontend/android/`), sin lógica de negocio duplicada.

## Repository Structure

```
backend/
  Finances.Domain/         Entidades (Entities/Entities.cs), enums (Enums/Enums.cs), base classes (Common/)
  Finances.Application/    Interfaces (Interfaces/), DTOs por feature (DTOs/<Feature>/), abstracciones (Abstractions/)
  Finances.Infrastructure/ EF Core (Persistence/FinancesDbContext.cs), Repositories/, Security/ + Services/ (JWT, hashing, lógica de negocio), DependencyInjection/
  Finances.Api/             Controllers/, Middleware/ (manejo de excepciones), Program.cs (pipeline), appsettings*.json
database/
  init.sql                  Esquema base completo (crea BD y ~19 tablas)
  patch-income-recurrence.sql, schema-sync-fase1.sql   Parches idempotentes aplicados después de init.sql
frontend/
  src/app/core/             Guards, interceptors, modelos TS, servicios (api.service, api-endpoint.service, auth.service)
  src/app/layout/           Shell principal (sidebar/nav) para rutas autenticadas
  src/app/features/<mod>/   Un módulo por página: auth, dashboard, account, categories, incomes, expenses, reports, calendar, checklist, settings
  src/environments/         Config de entorno (apiUrl)
  android/                  Proyecto nativo Android generado por Capacitor (no editar a mano salvo necesidad real)
docs/                        Documentación ampliada (arquitectura, base de datos)
```

## Technology Stack

- **Backend**: .NET 8 (`net8.0`), ASP.NET Core Web API, EF Core 8 + `Microsoft.EntityFrameworkCore.SqlServer` 8.0.13, `BCrypt.Net-Next` 4.0.3 (hashing), `Microsoft.AspNetCore.Authentication.JwtBearer` 8.0.13, `Swashbuckle.AspNetCore` 7.2.0 (Swagger). SDK fijado en [global.json](global.json) (`8.0.101`).
- **Frontend**: Angular 19.2 (NgModules), TypeScript 5.7 (`strict: true` + flags extra de Angular), RxJS 7.8, Capacitor 7.6 (Android), Angular Material 19 + CDK (uso acotado: `MatIconModule`, `MatProgressSpinnerModule` — no reemplaza el sistema de diseño propio en `styles.scss`). Sin librería de estado.
- **Base de datos**: SQL Server (T-SQL), sin ORM-driven migrations.
- **CI/CD**: no configurado. `.github/workflows/` existe pero está vacío — no inventes pipelines que no existen.

## Development Rules

- Cambios mínimos y trazables: toca solo lo necesario para la tarea pedida, no reescribas módulos enteros ni cambies arquitectura sin una razón técnica clara y explícita del usuario.
- Sigue la Clean Architecture existente: `Domain` no depende de nada, `Application` solo de `Domain`, `Infrastructure` implementa interfaces de `Application`, `Api` orquesta. No metas lógica de negocio en controllers ni acceso a datos fuera de `Infrastructure`.
- Antes de crear un servicio, DTO, repositorio o componente nuevo, busca si ya existe algo equivalente en `Finances.Application/Interfaces`, `Finances.Infrastructure/Services` o `frontend/src/app/core` y reutilízalo o extiéndelo.
- El aislamiento por usuario (`UserId`/`OwnerUserId`) se aplica manualmente en cada repositorio — si agregas una entidad o query nueva, replica ese patrón; no asumas que EF lo filtra automáticamente.
- No agregues dependencias (NuGet o npm) salvo necesidad real; no hay librería de UI ni de estado en el frontend — no la introduzcas sin que el usuario lo pida explícitamente.
- No crees flujos de migraciones EF Core nuevos: el esquema se versiona a mano en `database/*.sql` (ver [docs/database.md](docs/database.md)). Si cambias el modelo en `Finances.Domain`, refleja el cambio también en el SQL correspondiente.

## Coding Conventions

- **Backend**: entidades y enums centralizados en un solo archivo por carpeta (`Entities/Entities.cs`, `Enums/Enums.cs`) — sigue ese patrón salvo que el usuario pida separarlos. Entidades heredan de `AuditableEntity` (Id, CreatedAt/By, UpdatedAt/By, IsActive, IsDeleted) o `UserOwnedEntity` (añade `UserId`) — nunca elimines soft-delete (`IsDeleted`) por un delete físico sin que se pida. DTOs organizados por feature bajo `DTOs/<Feature>/`. Respuestas de la API envueltas en `ApiResponse<T>` (`Ok()`/`Fail()`).
- **Frontend**: un componente de página por feature bajo `features/<modulo>/pages/`, nombre `*-page.component.*`. Llamadas HTTP centralizadas en `ApiService`, nunca `HttpClient` directo desde un componente. URLs construidas con `ApiEndpointService`, nunca hardcodees la base URL.
- Comentarios solo cuando explican un porqué no evidente (reglas de negocio, workarounds); el código debe ser autoexplicativo por nombres claros.

## Database

Ver [docs/database.md](docs/database.md) para el detalle de tablas y relaciones. Resumen operativo:
- No existen EF Core Migrations. El esquema vive en `database/init.sql` (crea la BD y ~19 tablas) más dos parches idempotentes (`patch-income-recurrence.sql`, `schema-sync-fase1.sql`) que se ejecutan después a mano.
- Todo cambio de esquema debe reflejarse como SQL nuevo y reproducible (usa el mismo patrón idempotente `IF COL_LENGTH(...) IS NULL BEGIN ... END` de los scripts existentes) y, en paralelo, en las entidades de `Finances.Domain` y el `OnModelCreating` de `FinancesDbContext`. No hagas cambios destructivos (DROP, pérdida de datos) salvo que el usuario lo pida explícitamente.
- `schema-sync-fase1.sql` es un superconjunto de `patch-income-recurrence.sql` (se solapan) — no asumas que son pasos secuenciales independientes; ambos existen hoy, no los borres sin confirmar con el usuario.

## Testing

- **Backend**: no hay proyecto de tests (`*.Tests`) en la solución. Antes de decir "está probado", compila y ejecuta manualmente contra la base de datos/API si es posible; no inventes resultados de tests que no existen.
- **Frontend**: no hay archivos `*.spec.ts` y `karma`/`jasmine-core` no están en `devDependencies`, aunque existe el script `npm test` (`ng test`) — hoy fallaría tal cual está. Si agregas tests, instala primero las dependencias necesarias y dilo explícitamente.

## Build

```bash
dotnet restore .\FinancesPlatform.sln
dotnet build .\FinancesPlatform.sln
```

```bash
cd frontend
npm install
npm run build
```

## Running the Project

Backend (requiere SQL Server accesible, `database/init.sql` + parches ya ejecutados, y los secretos configurados con `dotnet user-secrets` dentro de `backend/Finances.Api` — ver Security Rules):
```bash
dotnet run --project .\backend\Finances.Api\Finances.Api.csproj
```
Swagger queda disponible en `/swagger` (está habilitado siempre, no solo en Development — ver Security Rules).

Frontend:
```bash
cd frontend
npm start
```
Corre en `http://localhost:4200` y apunta por defecto a `http://localhost:5207/api` (`src/environments/environment.ts`); también se puede sobreescribir en runtime desde la pantalla de cuenta (`localStorage` key `finances_api_connection`, usado para tunnel/ngrok en dev).

## Validation Before Finishing

Antes de dar un cambio por terminado, ejecuta lo que aplique según lo que tocaste:
- Backend: `dotnet build .\FinancesPlatform.sln` (falla en error, no lo ignores ni comentes código para que compile).
- Frontend: `npm run build` en `frontend/` (y `ng lint` si el usuario lo pide explícitamente — no hay linter configurado por defecto).
- Si tocaste el esquema de BD, valida que el script SQL nuevo corre limpio contra una copia de la BD (o al menos que es sintácticamente correcto e idempotente).
- No hay CI configurado: no afirmes que "el pipeline pasó" porque no existe. Reporta solo lo que ejecutaste tú mismo.

## Security Rules

- Los secretos locales (`ConnectionStrings:DefaultConnection`, `Jwt:Key`) ya NO están en `appsettings.json` — se movieron a `dotnet user-secrets` (scope del proyecto `Finances.Api`, `UserSecretsId` en el csproj). `appsettings.json` solo tiene placeholders (`SET_VIA_USER_SECRETS_OR_ENV_VAR`). Para levantar el backend en una máquina nueva, corre `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..."` y `dotnet user-secrets set "Jwt:Key" "..."` dentro de `backend/Finances.Api`. Nunca vuelvas a poner un secreto real directamente en `appsettings.json` — usa siempre user-secrets (dev) o variables de entorno (otros entornos).
- CORS en `Program.cs` está configurado como `AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()` — abierto a propósito en esta etapa del proyecto; no lo endurezcas por tu cuenta, es una decisión que le corresponde al usuario.
- Nunca pongas contraseñas, tokens, API keys o connection strings reales en código, commits, ni en la documentación que generes. Usa siempre placeholders (`DATABASE_URL=`, `JWT_KEY=`, etc.).
- El allowlist de administradores está hardcodeado en `Finances.Infrastructure/Services/SecurityAndUserServices.cs` (`AuthService`, emails que se auto-promueven a rol Administrator en cada login). Es una decisión de producto existente — no la elimines ni la "arregles" sin que el usuario lo pida.
- Passwords se hashean con BCrypt; no cambies el algoritmo de hashing sin instrucción explícita (rompería el login de usuarios existentes).
- Aislamiento por usuario es manual (repositorios), no hay filtros globales de EF — cualquier query o endpoint nuevo debe validar `userId`/`isAdmin` explícitamente o introduce una fuga de datos entre usuarios.

## Files That Require Special Care

- `backend/Finances.Api/appsettings.json` — solo placeholders, los secretos reales viven en `dotnet user-secrets` (ver Security Rules). No pongas valores reales aquí.
- `database/*.sql` — son la única fuente de verdad del esquema; edítalos con cuidado y de forma idempotente, nunca los reemplaces por una migración EF sin acordarlo con el usuario.
- `Finances.Infrastructure/Persistence/FinancesDbContext.cs` — el `OnModelCreating` tiene seeds con GUIDs hardcodeados (roles, métodos de pago, categorías); si cambias esos GUIDs rompes las referencias del SQL de seed.
- `frontend/android/` — proyecto nativo generado por Capacitor; no lo edites a mano salvo necesidad real, se resincroniza con `npm run android:sync`.
- Archivos `*.log` y `artifacts/` en la raíz — son salidas locales de build/diagnóstico, ya ignorados por git; no los commitees ni los documentes como si fueran parte del proyecto.

## AI Working Guidelines

- Primero entiende, después documenta, después prepara, después modifica — nunca al revés. Sigue el flujo completo de una funcionalidad (frontend → API → servicio → repositorio → BD) antes de cambiar cualquier parte de él.
- No inventes endpoints, tablas, campos, comandos ni resultados de ejecución que no hayas verificado tú mismo en este repositorio.
- No sobrediseñes: no agregues capas, interfaces o abstracciones nuevas para una funcionalidad usada una sola vez.
- Si descubres una regla de negocio, convención o restricción importante que no estaba documentada, actualiza este archivo o `docs/` — pero solo conocimiento estable, no el detalle de cada cambio puntual que hagas.
- No hagas commit ni push salvo que el usuario lo pida explícitamente en ese momento.
