# CLAUDE.md

Este proyecto usa [AGENTS.md](AGENTS.md) como fuente principal de reglas de trabajo, arquitectura y convenciones — léelo primero, aplica para Claude igual que para cualquier otro agente. [README.md](README.md) y [docs/](docs/) cubren instalación, ejecución y modelo de datos.

Instrucciones específicas de Claude Code (no cubiertas en AGENTS.md porque son de la herramienta, no del proyecto):

- Antes de compilar o ejecutar `dotnet`/`npm`, usa Bash/PowerShell normalmente — no hay tareas de VS Code ni scripts custom fuera de los ya documentados en AGENTS.md.
- Si vas a tocar `backend/Finances.Api/appsettings.json`, revisa primero [AGENTS.md § Security Rules](AGENTS.md#security-rules) — trae secretos de desarrollo commiteados a propósito documentados ahí.
- No hay skill ni agente de este repo configurado en `.claude/`; si creas uno en el futuro, documenta por qué en este archivo, sin duplicar el contenido de AGENTS.md.
