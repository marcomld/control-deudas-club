# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 2 — Motor Financiero de Consumos, Abonos y Saldos
- **Estado general:** Hito 1 completado y validado (`dotnet build` y `dotnet test` 100% en verde)
- **Última actualización:** 2026-12-26

---

## Siguiente Paso Inmediato

1. Crear rama `feature/hito-2-motor-financiero` desde `develop`.
2. Implementar en `ClubDeudas.Application` los DTOs, contratos y servicios del motor financiero:
   - `IClienteService` / `ClienteService` (crear, editar, listar con saldo calculado, filtrar por `AlDia` / `Pendiente` / `EnMora`, obtener detalle e historial cronológico).
   - `IConsumoService` / `ConsumoService` (registrar consumo con abono inicial opcional en transacción atómica, anulación lógica con motivo obligatorio).
   - `IAbonoService` / `AbonoService` (distribución automática **FIFO** y **Manual**, vista previa de aplicación, bloqueo de montos `<= 0` o sobrepagos, anulación lógica revirtiendo saldos de consumos afectados).
   - `IDashboardService` / `DashboardService` (Total por Cobrar, Cobrado Hoy, Cobrado Mes, alertas de clientes en mora).
3. Implementar la suite completa de pruebas unitarias financieras en `tests/ClubDeudas.UnitTests/` cubriendo todos los escenarios reales del club.
4. Validar `dotnet build` y `dotnet test` al 100%, actualizar documentación y abrir PR a `develop`.

---

## Checklist de Progreso por Hito

### Hito 1: Configuración Base y Modelo de Datos
- [x] Solución `.sln` y estructura Clean Architecture creada
- [x] Entidades de dominio y enums implementados
- [x] `ClubDeudasDbContext` + Fluent API + migración SQLite inicial
- [x] Auditoría automática (`LogAuditoria`) en `SaveChangesAsync`
- [x] Workflow CI en `.github/workflows/ci.yml`

### Hito 2: Motor Financiero de Consumos, Abonos y Saldos
- [ ] Casos de uso de Clientes y cálculo de estado (`AlDia`, `Pendiente`, `EnMora`)
- [ ] Registro y anulación lógica de Consumos (con abono inicial opcional)
- [ ] Registro y anulación lógica de Abonos (FIFO y Manual)
- [ ] Servicio de métricas de Dashboard
- [ ] Pruebas unitarias financieras al 100%

### Hito 3: Interfaz de Usuario MVP (Blazor RCL)
- [ ] Layout responsivo mobile-first
- [ ] Pantalla Dashboard + alertas en mora
- [ ] Pantalla Directorio de Clientes + Detalle/Historial con notas
- [ ] Pantallas de Registro de Consumo y Registro de Abono
- [ ] Validación funcional en `ClubDeudas.Web`

### Hito 4: Auditoría, Configuración, Respaldos y Exportación
- [ ] Pantalla de Configuración (`DiasUmbralMora`, nombre del club, moneda)
- [ ] Exportación PDF (estado de cuenta) y CSV (movimientos)
- [ ] Respaldo y restauración local de SQLite
- [ ] Visor de `LogAuditoria`

### Hito 5: Empaquetado Android APK y Despliegue
- [ ] Integración `ClubDeudas.UI` en `ClubDeudas.Maui` con SQLite local
- [ ] Configuración Android APK (ícono, splash, Release)
- [ ] Pruebas de aceptación completas
- [ ] Guía `docs/DESPLIEGUE.md`

---

## Decisiones Técnicas Registradas

- **Arquitectura multiplataforma:** Se eligió .NET 8 + .NET MAUI Blazor Hybrid + Razor Class Library para reutilizar el 100% de la UI entre Web y Android APK.
- **Modelo contable:** Separación estricta entre `Consumo` y `Abono` vinculados mediante `AplicacionAbono` para soportar pagos parciales, deudas múltiples y distribución FIFO o manual sin pérdida de trazabilidad.
- **Separación de soluciones Web/Core vs. Móvil:** `ClubDeudas.sln` incluye los 6 proyectos multiplataforma (`Domain`, `Application`, `Infrastructure`, `UI`, `Web`, `UnitTests`) para que `dotnet build` y `dotnet test` ejecuten sin requerir el workload Android en entornos CI Linux estándar; `ClubDeudas.Mobile.sln` agrega `src/ClubDeudas.Maui` para compilación móvil Android.
- **SDK fijado:** Se agregó `global.json` fijando .NET 8 (`8.0.100`, `rollForward: latestFeature`) para reproducibilidad.
- **Eliminación restringida en BD:** Todas las llaves foráneas financieras usan `DeleteBehavior.Restrict` para proteger la inmutabilidad contable.
- **Abstracción de reloj (`IRelojSistema`):** Permite pruebas unitarias deterministas de días de mora y métricas diarias/mensuales.

---

## Bitácora de Avance

### [Inicialización] — Repositorio y Documentación Base
- **Resumen:** Creación de `README.md`, `AGENTS.md`, `docs/ARQUITECTURA.md`, `docs/FLUJO_PANTALLAS.md`, `docs/PLAN_HITOS.md`, `docs/ESTADO_PROYECTO.md` y plantillas de GitHub.
- **Próximo objetivo:** Ejecutar Hito 1.

### [2026-12-26] — Hito 1: Configuración Base, Solución .NET y Modelo de Datos
- **Resumen:** Se organizó la documentación en `docs/` y `.github/`, se creó la solución Clean Architecture en .NET 8 (`ClubDeudas.sln` y `ClubDeudas.Mobile.sln`), se implementaron todas las entidades y enums del dominio, se configuró `ClubDeudasDbContext` con Fluent API (`decimal(18,2)` e índices), migración inicial `InitialCreate`, auditoría automática en `SaveChanges`/`SaveChangesAsync` y workflow CI en GitHub Actions.
- **Archivos clave:** `global.json`, `ClubDeudas.sln`, `ClubDeudas.Mobile.sln`, `src/ClubDeudas.Domain/Entities/*`, `src/ClubDeudas.Domain/Enums/*`, `src/ClubDeudas.Application/Common/Interfaces/IClubDeudasDbContext.cs`, `src/ClubDeudas.Infrastructure/Persistence/ClubDeudasDbContext.cs`, `src/ClubDeudas.Infrastructure/Persistence/Configurations/*`, `src/ClubDeudas.Infrastructure/Persistence/Migrations/*`, `src/ClubDeudas.Maui/*`, `tests/ClubDeudas.UnitTests/Persistence/ClubDeudasDbContextTests.cs`, `.github/workflows/ci.yml`.
- **Validación:** `dotnet build ClubDeudas.sln --configuration Release` (0 errores, 0 advertencias) y `dotnet test ClubDeudas.sln` (3/3 pruebas aprobadas).
- **Próximo objetivo:** Ejecutar Hito 2 (Motor Financiero de Consumos, Abonos y Saldos).
