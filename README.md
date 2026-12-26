# Control de Deudas y Abonos — Club de Nutrición

Sistema multiplataforma para la gestión de clientes, consumos, cuentas por cobrar y abonos parciales en un club de nutrición. Diseñado para registrar de forma clara cargos diarios, pagos parciales, abonos a deudas acumuladas y estados de cuenta por cliente.

## Objetivo del MVP

Resolver el control diario de saldos pendientes por cliente cuando existen pagos parciales, deudas acumuladas de días anteriores y consumos nuevos en la misma visita, separando el registro de **Consumos** del registro de **Abonos** para garantizar trazabilidad exacta de cada centavo.

## Stack Tecnológico

- **Plataforma:** .NET 8 (Multiplataforma: Web + Android APK)
- **Interfaz de Usuario:** .NET MAUI Blazor Hybrid + Razor Class Library (RCL) compartida
- **Arquitectura:** Clean Architecture (Domain, Application, Infrastructure, Presentation)
- **Persistencia:** Entity Framework Core (SQLite local *offline-first* en móvil / SQL Server o PostgreSQL opcional para sincronización Web/API)
- **Pruebas:** xUnit + FluentAssertions (enfoque estricto en cálculos de saldos y distribución de abonos)
- **Control de Versiones:** Git + GitHub (`main` / `develop` + Conventional Commits)

## Estructura del Repositorio

```text
.
├── AGENTS.md                         # Instrucciones de trabajo autónomo para el agente (Antigravity)
├── README.md                         # Documentación principal del proyecto
├── .gitignore                        # Exclusiones estándar de .NET / MAUI / IDE
├── .github/
│   ├── PULL_REQUEST_TEMPLATE.md      # Checklist obligatorio de Pull Requests
│   └── ISSUE_TEMPLATE/
│       ├── bug_report.md             # Plantilla de reporte de errores
│       ├── feature_request.md        # Plantilla de funcionalidades
│       └── task_tecnica.md           # Plantilla de tareas técnicas
└── docs/
    ├── ARQUITECTURA.md               # Modelo de datos, reglas financieras y arquitectura técnica
    ├── FLUJO_PANTALLAS.md            # Flujo UX/UI de las pantallas del MVP
    ├── PLAN_HITOS.md                 # Hoja de ruta de los 5 hitos con criterios de aceptación
    └── ESTADO_PROYECTO.md            # Bitácora viva actualizada automáticamente en cada hito
```

## Mapa de Hitos

| Hito | Nombre | Estado |
| :--- | :--- | :--- |
| **Hito 1** | Configuración base, solución .NET, Clean Architecture y Modelo de Datos | Completado |
| **Hito 2** | Motor de Deudas, Consumos y Abonos (Lógica de negocio + Pruebas unitarias) | Completado |
| **Hito 3** | Interfaz de Usuario MVP (Dashboard, Directorio de Clientes, Registro de Movimientos) | Completado |
| **Hito 4** | Reglas no funcionales: Auditoría, Respaldos, Filtros de Mora y Exportación (PDF/CSV) | Completado |
| **Hito 5** | Empaquetado Android APK (.NET MAUI), Pruebas integrales y Despliegue | En progreso |

> El estado detallado y actualizado se mantiene en [`docs/ESTADO_PROYECTO.md`](docs/ESTADO_PROYECTO.md).

## Flujo de Ramas y Commits

- `main`: Rama de producción estable. Solo recibe merges desde `develop` o PRs verificados.
- `develop`: Rama de integración continua de hitos.
- `feature/hito-X-descripcion`: Ramas de trabajo por hito o tarea.
- **Commits:** Usar [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`).

## Arranque Rápido (una vez inicializada la solución en Hito 1)

```bash
# Restaurar dependencias
dotnet restore

# Ejecutar pruebas unitarias
dotnet test

# Ejecutar versión Web (cuando esté configurada)
dotnet run --project src/ClubDeudas.Web
```
