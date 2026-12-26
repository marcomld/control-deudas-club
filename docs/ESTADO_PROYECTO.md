# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 3 — Interfaz de Usuario MVP (Blazor RCL Compartida)
- **Estado general:** Hitos 1 y 2 completados y validados (21/21 pruebas financieras en verde)
- **Última actualización:** 2026-12-26

---

## Siguiente Paso Inmediato

1. Crear rama `feature/hito-3-interfaz-blazor-rcl` desde `develop`.
2. Construir en `src/ClubDeudas.UI` (Razor Class Library compartida):
   - Layout responsivo *mobile-first* (`MainLayout.razor` con barra inferior en móvil y menú lateral en escritorio) y hoja de estilos compartida `wwwroot/css/clubdeudas.css`.
   - Pantalla 1 (`/`): Dashboard Principal con KPIs (Total por Cobrar, Cobrado Hoy, Cobrado Mes), alertas de clientes en mora y acciones rápidas (`+ Registrar Consumo`, `+ Registrar Abono`).
   - Pantalla 2 (`/clientes` y `/clientes/{ClienteId:guid}`): Directorio con búsqueda instantánea, chips (`Todos`, `Con deuda`, `En mora`, `Al día`), modal de creación/edición de cliente, vista de deudas activas e historial cronológico con notas y anulación con motivo obligatorio.
   - Pantalla 3 (`/consumos/nuevo` y `/abonos/nuevo`): Formulario de Consumo con abono inicial opcional y cálculo en vivo; Formulario de Abono con selector FIFO vs. Manual y vista previa en vivo.
3. Conectar `ClubDeudas.Web` a las páginas compartidas de `ClubDeudas.UI`, compilar, probar y validar en navegador real.
4. Actualizar `docs/ESTADO_PROYECTO.md`, `README.md` y abrir/integrar PR a `develop`.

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
- **Integridad en anulación de consumos:** Un consumo con abonos activos aplicados no puede anularse directamente hasta anular primero sus abonos asociados, evitando dinero huérfano o saldos inconsistentes. Al anular un abono, los saldos de los consumos afectados se recalculan desde `MontoTotal - SUM(AplicacionAbono activas)`.

---

## Bitácora de Avance

### [Inicialización] — Repositorio y Documentación Base
- **Resumen:** Creación de `README.md`, `AGENTS.md`, `docs/ARQUITECTURA.md`, `docs/FLUJO_PANTALLAS.md`, `docs/PLAN_HITOS.md`, `docs/ESTADO_PROYECTO.md` y plantillas de GitHub.
- **Próximo objetivo:** Ejecutar Hito 1.

### [2026-12-26] — Hito 1: Configuración Base, Solución .NET y Modelo de Datos
- **Resumen:** Se organizó la documentación en `docs/` y `.github/`, se creó la solución Clean Architecture en .NET 8 (`ClubDeudas.sln` y `ClubDeudas.Mobile.sln`), se implementaron todas las entidades y enums del dominio, se configuró `ClubDeudasDbContext` con Fluent API (`decimal(18,2)` e índices), migración inicial `InitialCreate`, auditoría automática en `SaveChanges`/`SaveChangesAsync` y workflow CI en GitHub Actions.
- **Validación:** `dotnet build ClubDeudas.sln --configuration Release` (0 errores, 0 advertencias) y `dotnet test ClubDeudas.sln` (3/3 pruebas aprobadas).

### [2026-12-26] — Hito 2: Motor Financiero de Consumos, Abonos y Saldos
- **Resumen:** Se implementaron los casos de uso y servicios financieros en `ClubDeudas.Application` (`ClienteService`, `ConsumoService`, `AbonoService`, `DashboardService`, `ConfiguracionService` y `CalculoFinancieroHelper`) con transacciones atómicas, redondeo `decimal` a 2 decimales, distribución FIFO y Manual, vista previa FIFO, bloqueo de sobrepagos y recálculo de saldos al anular abonos.
- **Archivos clave:** `src/ClubDeudas.Application/DTOs/*`, `src/ClubDeudas.Application/Interfaces/IServiciosFinancieros.cs`, `src/ClubDeudas.Application/Services/*`, `tests/ClubDeudas.UnitTests/Helpers/EntornoFinancieroPrueba.cs`, `tests/ClubDeudas.UnitTests/Services/*`.
- **Validación:** `dotnet build ClubDeudas.sln --configuration Release` (0 errores, 0 advertencias) y `dotnet test ClubDeudas.sln` (21/21 pruebas aprobadas).
- **Próximo objetivo:** Ejecutar Hito 3 (Interfaz de Usuario MVP en Blazor RCL Compartida).
