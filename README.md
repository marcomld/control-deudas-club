# Control de Deudas y Abonos — Club de Nutrición

Sistema multiplataforma para la gestión de clientes, consumos, cuentas por cobrar y abonos parciales en un club de nutrición. Diseñado para registrar de forma clara cargos diarios, pagos parciales, abonos a deudas acumuladas y estados de cuenta por cliente.

## Objetivo del MVP

Resolver el control diario de saldos pendientes por cliente cuando existen pagos parciales, deudas acumuladas de días anteriores y consumos nuevos en la misma visita, separando el registro de **Consumos** del registro de **Abonos** para garantizar trazabilidad exacta de cada centavo.

## Stack Tecnológico

- **Plataforma:** .NET 8 (Multiplataforma: Web + Android APK)
- **Interfaz de Usuario:** .NET MAUI Blazor Hybrid + Razor Class Library (`ClubDeudas.UI`) compartida al 100%
- **Arquitectura:** Clean Architecture (`Domain`, `Application`, `Infrastructure`, `UI`, `Web`, `Maui`)
- **Persistencia:** Entity Framework Core + SQLite local *offline-first* con auditoría automática (`LogAuditoria`)
- **Exportación y Respaldos:** Estado de cuenta PDF 1.4 (sin dependencias nativas), movimientos CSV UTF-8 BOM y respaldo/restauración SQLite verificada
- **Pruebas:** xUnit + FluentAssertions (26 pruebas unitarias, de persistencia y de aceptación E2E)
- **CI/CD:** GitHub Actions (`.github/workflows/ci.yml`) con compilación, pruebas y empaquetado de APK Android

## Estructura del Repositorio

```text
.
├── AGENTS.md                         # Instrucciones de trabajo autónomo para el agente (Antigravity)
├── README.md                         # Documentación principal del proyecto
├── global.json                       # SDK .NET 8 fijado
├── ClubDeudas.sln                    # Solución principal (Core, UI, Web y Pruebas)
├── ClubDeudas.Mobile.sln             # Solución completa incluyendo .NET MAUI Android
├── .github/
│   ├── workflows/ci.yml              # CI: build, pruebas y compilación APK Android
│   ├── PULL_REQUEST_TEMPLATE.md      # Checklist obligatorio de Pull Requests
│   └── ISSUE_TEMPLATE/               # Plantillas de issues
├── docs/
│   ├── ARQUITECTURA.md               # Modelo de datos, reglas financieras y arquitectura técnica
│   ├── FLUJO_PANTALLAS.md            # Flujo UX/UI de las pantallas del MVP
│   ├── PLAN_HITOS.md                 # Hoja de ruta de los 5 hitos con criterios de aceptación
│   ├── ESTADO_PROYECTO.md            # Bitácora viva actualizada en cada hito
│   └── DESPLIEGUE.md                 # Guía paso a paso para Web y firma/instalación de APK Android
├── src/
│   ├── ClubDeudas.Domain/            # Entidades, enums y excepciones de dominio
│   ├── ClubDeudas.Application/       # Servicios financieros, DTOs e interfaces
│   ├── ClubDeudas.Infrastructure/    # EF Core SQLite, migraciones, auditoría, PDF/CSV y respaldos
│   ├── ClubDeudas.UI/                # Razor Class Library compartida (Web + MAUI)
│   ├── ClubDeudas.Web/               # Host Web Blazor Server
│   └── ClubDeudas.Maui/              # Host nativo Android .NET MAUI Blazor Hybrid
└── tests/
    └── ClubDeudas.UnitTests/         # Pruebas unitarias y E2E de aceptación
```

## Mapa de Hitos

| Hito | Nombre | Estado |
| :--- | :--- | :--- |
| **Hito 1** | Configuración base, solución .NET, Clean Architecture y Modelo de Datos | Completado |
| **Hito 2** | Motor de Deudas, Consumos y Abonos (Lógica de negocio + Pruebas unitarias) | Completado |
| **Hito 3** | Interfaz de Usuario MVP (Dashboard, Directorio de Clientes, Registro de Movimientos) | Completado |
| **Hito 4** | Reglas no funcionales: Auditoría, Respaldos, Filtros de Mora y Exportación (PDF/CSV) | Completado |
| **Hito 5** | Empaquetado Android APK (.NET MAUI), Pruebas integrales y Despliegue | Completado |

> El detalle de avances y decisiones técnicas se mantiene en [`docs/ESTADO_PROYECTO.md`](docs/ESTADO_PROYECTO.md).

## Arranque Rápido

```bash
# Restaurar y compilar solución principal
dotnet restore ClubDeudas.sln
dotnet build ClubDeudas.sln --configuration Release

# Ejecutar pruebas unitarias y de aceptación (26 pruebas)
dotnet test ClubDeudas.sln --configuration Release

# Ejecutar versión Web
dotnet run --project src/ClubDeudas.Web

# Compilar APK Android (.NET MAUI - requiere workload maui-android)
dotnet publish src/ClubDeudas.Maui/ClubDeudas.Maui.csproj -f net8.0-android -c Release
```

Consulta [`docs/DESPLIEGUE.md`](docs/DESPLIEGUE.md) para instrucciones completas de publicación Web, generación de keystore y firma del APK Android.
