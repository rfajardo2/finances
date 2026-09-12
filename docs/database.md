# Base de datos

Motor: **SQL Server** (T-SQL). No hay Entity Framework Core Migrations en el proyecto — el esquema se versiona a mano mediante scripts SQL en `database/`. `Finances.Infrastructure/Persistence/FinancesDbContext.cs` mapea contra este esquema vía Fluent API (`OnModelCreating`), pero nunca genera ni aplica migraciones.

## Convención de scripts

| Archivo | Rol |
|---|---|
| `database/init.sql` | Crea la base `FinancesPlatformDb` y el esquema completo (~19 tablas) con datos semilla iniciales. Es el punto de partida obligatorio en cualquier instancia nueva. |
| `database/patch-income-recurrence.sql` | Parche idempotente posterior: agrega columnas a `RecurrenceRules`, semillas adicionales de `IncomeMethods` y una cuenta financiera por defecto para usuarios sin una. |
| `database/schema-sync-fase1.sql` | Parche idempotente que **incluye y extiende** lo anterior (agrega las mismas columnas a `RecurrenceRules`, renombra `Interval` → `IntervalValue` vía `sp_rename`, y semillas de `PaymentMethods`). |

Ambos parches usan el patrón `IF COL_LENGTH('Tabla', 'Columna') IS NULL BEGIN ALTER TABLE ... END`, por lo que se pueden re-ejecutar sin error. Al día de hoy `schema-sync-fase1.sql` es un superconjunto de `patch-income-recurrence.sql` — se solapan pero ambos existen en el repo; no asumas que uno reemplaza al otro sin confirmarlo con el equipo.

**Si necesitas cambiar el esquema**: añade un script SQL nuevo siguiendo el mismo patrón idempotente (o extiende uno de los parches existentes si el cambio es del mismo tema), y refleja el cambio en paralelo en la entidad correspondiente de `Finances.Domain/Entities` y, si aplica, en el `OnModelCreating` de `FinancesDbContext`. No introduzcas EF Core Migrations sin acordarlo explícitamente con el usuario — cambiaría la fuente de verdad del esquema para todo el proyecto.

## Tablas principales (de `init.sql`)

Todas las tablas usan `UNIQUEIDENTIFIER` como PK (`DEFAULT NEWID()`) y comparten un patrón de auditoría: `CreatedAt/CreatedBy`, `UpdatedAt/UpdatedBy`, `IsActive`, `IsDeleted` (borrado lógico, nunca DELETE físico salvo excepción explícita).

- **Roles, Permissions** — catálogos RBAC.
- **Users** — autoreferenciada (`PrimaryUserId` → `Users.Id`) para el modelo usuario primario/asociado; `Email` único.
- **UserRoles, UserPermissions** — tablas puente (PK compuesta) hacia `Users`.
- **IncomeCategories, ExpenseCategories** — FK a `Users` como dueño opcional (categorías globales o por usuario); índice único `(OwnerUserId, Name)`.
- **ExpenseSubcategories** — FK a `ExpenseCategories`; índice único `(ExpenseCategoryId, Name)`.
- **FinancialAccounts** — FK a `Users`; balance y moneda.
- **IncomeMethods, PaymentMethods** — catálogos.
- **RecurrenceRules** — FK a `Users`; frecuencia/intervalo/fechas, más flags de comportamiento (ver arriba).
- **Incomes** — FK a `Users`, `IncomeCategories`, `RecurrenceRules`, `IncomeMethods`, `FinancialAccounts`; índices `IX_Incomes_User_ScheduledDate`, `IX_Incomes_User_Status`.
- **Expenses** — FK a `Users`, `ExpenseCategories`, `ExpenseSubcategories`, `RecurrenceRules`, `PaymentMethods`, `FinancialAccounts`; índices `IX_Expenses_User_ScheduledDate`, `IX_Expenses_User_Status`.
- **Budgets, SavingsGoals** — FK a `Users` (`Budgets` también a `ExpenseCategories`).
- **Notifications** — FK a `Users`; índice `IX_Notifications_User_Read`.
- **ChecklistItems** — FK a `Users`; índice `(UserId, DueDate, Status)`.
- **ChecklistHistory** — FK a `ChecklistItems`, historial de cambios de estado.
- **UserSettings, DashboardWidgets** — FK a `Users`, preferencias/layout.
- **SystemSettings** — catálogo global clave/valor.
- **AuditLogs** — `UserId` nullable, registro genérico de cambios (`EntityName`, `ActionType`, `OldValues`/`NewValues`, `IpAddress`); índice `IX_AuditLogs_User_Entity` en `(UserId, EntityName, CreatedAt DESC)`.

## Seeds

`init.sql` inserta datos base con GUIDs hardcodeados: roles (Administrator/PrimaryUser/AssociatedUser), métodos de ingreso/pago (Transferencia/Efectivo/Tarjeta), categorías de ejemplo (Salario, Freelance, Hogar, Transporte) y subcategorías, más ajustes de `SystemSettings` (moneda/timezone/layout por defecto). Los parches agregan semillas adicionales (más métodos de pago/ingreso, cuentas financieras por defecto).

`FinancesDbContext.OnModelCreating` también define `HasData(...)` para algunas de estas mismas tablas (Roles, IncomeMethod, PaymentMethod, IncomeCategory, ExpenseCategory) con GUIDs hardcodeados — deben coincidir con los del SQL de seed; si cambias un GUID en un lado, cámbialo también en el otro.

## Conexión

La cadena de conexión vive en `backend/Finances.Api/appsettings.json` → `ConnectionStrings:DefaultConnection`. El valor commiteado apunta a una instancia SQL Server local de desarrollo con credenciales de ejemplo — ver [AGENTS.md § Security Rules](../AGENTS.md#security-rules) antes de reutilizarlo en cualquier entorno compartido.
