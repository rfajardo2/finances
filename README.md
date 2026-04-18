# Finances Platform

## Estructura
- `backend/Finances.Api`: Web API .NET
- `backend/Finances.Application`: contratos y DTOs
- `backend/Finances.Domain`: entidades y enums
- `backend/Finances.Infrastructure`: EF Core, seguridad, repositorios y servicios
- `frontend`: Angular web app
- `database/init.sql`: script base SQL Server
- `docs/architecture.md`: arquitectura Fase 0 y Fase 1

## Backend
1. Configure `backend/Finances.Api/appsettings.json`.
2. Restore packages: `dotnet restore .\FinancesPlatform.sln`
3. Run API: `dotnet run --project .\backend\Finances.Api\Finances.Api.csproj`
4. Swagger: `http://localhost:5000/swagger`

## Frontend
1. Install packages: `npm install`
2. Run: `npm start`
3. App: `http://localhost:4200`

## SQL Server
1. Abra SQL Server Management Studio.
2. Ejecute `database/init.sql`.
3. Ajuste la cadena de conexion de la API.
