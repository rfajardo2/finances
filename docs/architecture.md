# Finances Platform Architecture

## Resumen ejecutivo
Finances Platform es un SaaS financiero personal y familiar con foco en flujo de caja, control de recurrencias, checklist de cumplimiento y analitica operativa. Fase 0 y Fase 1 dejan una base real sobre Angular + .NET + SQL Server, desacoplando frontend, API, dominio y persistencia para crecer hacia funcionalidades avanzadas y cliente movil sin romper contratos ni duplicar reglas.

## Arquitectura implementada
- **Frontend** (`frontend/`): Angular 19 con NgModules (no standalone), estructurado en `core/` (guards, interceptors, modelos TS, servicios), `layout/` (shell autenticado) y `features/<modulo>/pages/` (una pagina por feature). Sin libreria de estado (RxJS + servicios) ni libreria de UI (SCSS puro con variables CSS para tema claro/oscuro). Empaquetado Android via Capacitor (`frontend/android/`).
- **Backend** (`backend/`): .NET 8 Web API en Clean Architecture real: `Finances.Domain` (sin dependencias) -> `Finances.Application` (interfaces + DTOs) -> `Finances.Infrastructure` (EF Core, repositorios, servicios, JWT/BCrypt) -> `Finances.Api` (controllers, middleware, `Program.cs`).
- **Base de datos** (`database/`): SQL Server como fuente de verdad. Esquema versionado a mano en scripts SQL (`init.sql` + parches idempotentes), sin EF Core Migrations — ver [docs/database.md](database.md).
- **Auditoria y borrado logico**: toda entidad hereda de `AuditableEntity` (Id, CreatedAt/By, UpdatedAt/By, IsActive, IsDeleted); las que pertenecen a un usuario heredan ademas de `UserOwnedEntity` (agrega `UserId`).
- JWT Bearer para autenticacion (HMAC-SHA256, expira a las 8h) y aislamiento de datos por `UserId`, aplicado explicitamente en cada repositorio (no hay global query filters de EF).
- Dashboard, calendario, checklist y reportes se construyen sobre el mismo modelo transaccional (`Incomes`/`Expenses`).

## Modulos Fase 0 y 1 (implementados)
Cada modulo tiene controller en `Finances.Api/Controllers`, servicio en `Finances.Infrastructure/Services` y pagina Angular en `frontend/src/app/features/<modulo>`:
- Auth (`api/auth`) — register/login, publico
- Users (`api/users`) — CRUD, escritura restringida a rol Administrator
- Categories (`api/categories`) — categorias de ingreso/gasto (globales o por usuario)
- Incomes (`api/incomes`) — CRUD + `options`, modo eventual/recurrente
- Expenses (`api/expenses`) — CRUD + `options`, modo eventual/recurrente
- Dashboard (`api/dashboard`) — `summary`
- Reports (`api/reports`) — `financial`
- Calendar (`api/calendar`) — `events`
- Checklist (`api/checklist`) — pendientes, alta rapida, cambio de estado
- Settings (`api/settings`) — restringido a rol Administrator
- Audit base — tabla `AuditLogs` en el modelo, sin UI de consulta todavia

## Decisiones tecnicas
- `DateOnly`/fechas programadas vs. reales separadas en `Incomes`/`Expenses` (`ScheduledDate` vs. `ActualDate`).
- DTOs estables por feature, pensados para consumo web y movil (misma app Angular empaquetada como Android).
- Servicios de aplicacion (`Finances.Infrastructure/Services`) concentran reglas y permisos; controllers quedan delgados.
- Repositorios por aggregate (`IUserRepository`, `IIncomeRepository`, `IExpenseRepository`, `ICategoryRepository`) para mantener el backend extensible.
- Respuestas de la API envueltas en `ApiResponse<T>` (`Ok()`/`Fail()`) para un contrato consistente.
- CORS abierto (`AllowAnyOrigin/Method/Header`) y Swagger habilitado siempre (no solo en Development) — decision deliberada de la etapa actual del proyecto, no un descuido a "corregir" sin acordarlo.

## Escalabilidad y riesgos
- En Fase 1 no se automatizan jobs de recurrencia ni exportadores PDF/Excel, pero el modelo ya los soporta (`RecurrenceRules` incluye flags `AutoGeneratePendingOccurrences`, `IncludeInCalendar`, `IncludeInChecklist`, `GenerateNotification`).
- Para Fase 2 se recomienda scheduler desacoplado y notificaciones push/email internas.
- Para app movil futura se puede generar cliente tipado desde OpenAPI (Swagger ya expuesto).
- No hay CI/CD configurado (`.github/workflows/` esta vacio) ni proyectos de test (backend o frontend) — ver [AGENTS.md](../AGENTS.md#testing) antes de asumir que algo esta cubierto por pruebas automatizadas.
- Los secretos locales (connection string, clave JWT) viven en `dotnet user-secrets`, no en `appsettings.json` — ver [AGENTS.md](../AGENTS.md#security-rules).
