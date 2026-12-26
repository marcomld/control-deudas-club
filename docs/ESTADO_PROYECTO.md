# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 4 — Auditoría, Configuración, Respaldos y Exportación
- **Estado general:** Hitos 1, 2 y 3 completados y validados (build Release sin advertencias, 21/21 pruebas y validación HTTP de `ClubDeudas.Web`)
- **Última actualización:** 2026-12-26

---

## Siguiente Paso Inmediato

1. Crear rama `feature/hito-4-auditoria-respaldos-exportacion` desde `develop`.
2. Implementar servicios y pantallas del Hito 4:
   - Pantalla `/configuracion` para editar `NombreClub`, `DiasUmbralMora` y `MonedaSimbolo`.
   - Exportación de Estado de Cuenta de cliente a **PDF** (QuestPDF) y movimientos a **CSV** (con botón directo desde el detalle del cliente y descarga desde Web/MAUI vía JS interop).
   - Servicio de respaldo y restauración local de la base de datos SQLite (`IRespaldoService` / `SqliteRespaldoService`) con validación de encabezado SQLite y copia segura (`VACUUM INTO` / respaldo íntegro).
   - Servicio y pantalla `/auditoria` para consultar `LogAuditoria` con filtros por entidad, acción y fecha.
3. Agregar pruebas unitarias para exportación PDF/CSV, respaldo/restauración SQLite y consulta de auditoría.
4. Validar `dotnet build` y `dotnet test`, actualizar documentación y abrir/integrar PR a `develop`.

---

## Checklist de Progreso por Hito

### Hito 1: Configuración Base y Modelo de Datos
- [x] Solución `.sln` y estructura Clean Architecture creada
- [x] Entidades de dominio y enums implementados
- [x] `ClubDeudasDbContext` + Fluent API + migración SQLite inicial
- [x] Auditoría automática (`LogAuditoria`) en `SaveChangesAsync`
- [x] Workflow CI en `.github/workflows/ci.yml`

### Hito 2: Motor Financiero de Consumos, Abonos y Saldos
- [x] Casos de uso de Clientes y cálculo de estado (`AlDia`, `Pendiente`, `EnMora`)
- [x] Registro y anulación lógica de Consumos (con abono inicial opcional)
- [x] Registro y anulación lógica de Abonos (FIFO y Manual)
- [x] Servicio de métricas de Dashboard
- [x] Pruebas unitarias financieras al 100%

### Hito 3: Interfaz de Usuario MVP (Blazor RCL)
- [x] Layout responsivo mobile-first
- [x] Pantalla Dashboard + alertas en mora
- [x] Pantalla Directorio de Clientes + Detalle/Historial con notas
- [x] Pantallas de Registro de Consumo y Registro de Abono
- [x] Validación funcional en `ClubDeudas.Web`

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
- **Integridad en anulación de consumos:** Un consumo con abonos activos aplicados no puede anularse directamente hasta anular primero sus abonos asociados, evitando dinero huérfano o saldos inconsistentes. Al anular un abono, los saldos de los consumos afectados se recalculan desde `MontoTotal - SUM(AplicacionAbono activas)`.
- **Interactividad RCL compatible con Web y MAUI:** En `ClubDeudas.Web`, `@rendermode="InteractiveServer"` se aplica a nivel de `Routes` en `App.razor` junto con `.AddAdditionalAssemblies(...)` en `Program.cs`, manteniendo todos los componentes de `ClubDeudas.UI` libres de atributos específicos de ASP.NET Core para su uso directo en .NET MAUI Blazor Hybrid.

---

## Bitácora de Avance

### [Inicialización] — Repositorio y Documentación Base
- **Resumen:** Creación de `README.md`, `AGENTS.md`, `docs/ARQUITECTURA.md`, `docs/FLUJO_PANTALLAS.md`, `docs/PLAN_HITOS.md`, `docs/ESTADO_PROYECTO.md` y plantillas de GitHub.

### [2026-12-26] — Hito 1: Configuración Base, Solución .NET y Modelo de Datos
- **Resumen:** Organización documental, solución Clean Architecture .NET 8, entidades/enums del dominio, `ClubDeudasDbContext` (SQLite + Fluent API + migración `InitialCreate`), auditoría automática y CI.
- **Validación:** Build Release sin errores ni advertencias; 3/3 pruebas aprobadas.

### [2026-12-26] — Hito 2: Motor Financiero de Consumos, Abonos y Saldos
- **Resumen:** Servicios financieros completos (`ClienteService`, `ConsumoService`, `AbonoService`, `DashboardService`, `ConfiguracionService`) con FIFO, Manual, vista previa, bloqueo de sobrepagos y anulación lógica con recálculo.
- **Validación:** Build Release sin errores ni advertencias; 21/21 pruebas aprobadas.

### [2026-12-26] — Hito 3: Interfaz de Usuario MVP (Blazor RCL Compartida)
- **Resumen:** Se construyó la interfaz compartida mobile-first en `ClubDeudas.UI` (layout con barra inferior móvil y menú lateral en escritorio, Dashboard con KPIs y alertas de mora, Directorio de Clientes con búsqueda y chips de filtro, Detalle/Historial cronológico con notas y modal de anulación, formularios de Registro de Consumo con cálculo en vivo y Registro de Abono con vista previa FIFO/Manual) y se conectó a `ClubDeudas.Web`.
- **Archivos clave:** `src/ClubDeudas.UI/wwwroot/css/clubdeudas.css`, `src/ClubDeudas.UI/Layout/MainLayout.razor`, `src/ClubDeudas.UI/Components/*`, `src/ClubDeudas.UI/Pages/*`, `src/ClubDeudas.Web/Components/App.razor`, `src/ClubDeudas.Web/Components/Routes.razor`, `src/ClubDeudas.Web/Program.cs`.
- **Validación:** Build Release 0 errores/0 advertencias, 21/21 pruebas unitarias y verificación HTTP 200 en `/`, `/clientes`, `/consumos/nuevo`, `/abonos/nuevo` y CSS RCL en `ClubDeudas.Web`.
- **Próximo objetivo:** Ejecutar Hito 4 (Auditoría, Configuración, Respaldos y Exportación PDF/CSV).
