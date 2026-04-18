# Finances Platform Architecture

## Resumen ejecutivo
Finances Platform se diseña como un SaaS financiero personal y familiar con foco en flujo de caja, control de recurrencias, checklist de cumplimiento y analitica operativa. Fase 0 y Fase 1 dejan una base real sobre Angular + .NET + SQL Server, desacoplando frontend, API, dominio y persistencia para crecer hacia funcionalidades avanzadas y cliente movil sin romper contratos ni duplicar reglas.

## Arquitectura propuesta
- Frontend Angular separado, con `core`, `layout` y `features`.
- Backend .NET Web API en Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api`.
- SQL Server como fuente de verdad, con auditoria, eliminacion logica y seeds base.
- JWT bearer para autenticacion y aislamiento por `UserId`.
- Dashboard, calendario, checklist y reportes construidos a partir del mismo modelo transaccional.

## Modulos Fase 0 y 1
- Auth
- Users
- Categories
- Incomes
- Expenses
- Dashboard
- Reports
- Calendar
- Checklist
- Settings
- Audit base

## Decisiones tecnicas
- `DateOnly` para separar fechas programadas y reales.
- DTOs estables pensados para consumo web y movil.
- Servicios de aplicacion para concentrar reglas y permisos.
- Repositorios por aggregate inicial para mantener el backend extensible.
- Query endpoints de lectura listos para especializar en Fase 2.

## Escalabilidad y riesgos
- En Fase 1 no se automatizan jobs de recurrencia ni exportadores PDF/Excel, pero el modelo ya los soporta.
- Para Fase 2 se recomienda scheduler desacoplado y notificaciones push/email internas.
- Para app movil futura se puede generar cliente tipado desde OpenAPI.
