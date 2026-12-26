# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 5 — Empaquetado Android (.NET MAUI APK), Pruebas Finales y Cierre
- **Estado general:** Hitos 1, 2, 3 y 4 completados y validados (25/25 pruebas en verde, 0 advertencias, rutas Web verificadas HTTP 200)
- **Última actualización:** 2026-12-26

---

## Siguiente Paso Inmediato

1. Crear rama `feature/hito-5-maui-android-despliegue` desde `develop`.
2. Completar `src/ClubDeudas.Maui` con integración total de `ClubDeudas.UI`, almacenamiento SQLite en `FileSystem.AppDataDirectory`, ícono SVG, splash screen SVG, `MainPage.xaml`, `App.xaml`, `Routes.razor`, `wwwroot/index.html`, `AndroidManifest.xml`, `MainActivity.cs`, `MainApplication.cs` y perfil Release para APK Android.
3. Verificar la compilación real de `ClubDeudas.Maui` para `net8.0-android` (usando el workload `maui-android` y `/opt/android-sdk`).
4. Agregar pruebas integrales de aceptación extremo a extremo (E2E) en `tests/ClubDeudas.UnitTests/` cubriendo el ciclo operativo completo del club.
5. Crear `docs/DESPLIEGUE.md` con guía paso a paso para ejecutar Web y compilar/firmar el APK Android.
6. Actualizar `docs/ESTADO_PROYECTO.md` como MVP Completado, actualizar `README.md`, cerrar PR del Hito 5 hacia `develop` y abrir PR final de lanzamiento `develop -> main`.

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
- [x] Pantalla de Configuración (`DiasUmbralMora`, nombre del club, moneda)
- [x] Exportación PDF (estado de cuenta) y CSV (movimientos)
- [x] Respaldo y restauración local de SQLite
- [x] Visor de `LogAuditoria`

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
- **Generación PDF 1.4 pura sin dependencias nativas:** `GeneradorPdfEstadoCuenta` produce documentos PDF 1.4 multi-página con `WinAnsiEncoding` (tildes y ñ) sin librerías nativas Skia/C++, garantizando compatibilidad 100% idéntica en Linux, Windows, macOS y Android APK.
- **Respaldo y restauración segura SQLite:** `SqliteRespaldoService` utiliza la API oficial `SqliteConnection.BackupDatabase` para copias en caliente sin corrupción y valida encabezado SQLite 3, `PRAGMA integrity_check` y presencia de tablas del esquema antes de reemplazar el archivo activo (creando copia `.bak` preventiva).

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
- **Resumen:** Layout mobile-first y pantallas Dashboard, Directorio de Clientes, Detalle/Historial, Nuevo Consumo y Nuevo Abono compartidas en `ClubDeudas.UI` y conectadas en `ClubDeudas.Web`.
- **Validación:** Build Release sin advertencias; 21/21 pruebas y HTTP 200 en todas las rutas Web.

### [2026-12-26] — Hito 4: Auditoría, Configuración, Respaldos y Exportación
- **Resumen:** Se implementaron `AuditoriaService`, `ExportacionService` (PDF 1.4 multi-página puro y CSV UTF-8 con BOM), `SqliteRespaldoService` (backup online y restauración verificada), helper JS de descargas, botones PDF/CSV en `ClienteDetalle`, pantalla `/configuracion` y visor `/auditoria`.
- **Archivos clave:** `src/ClubDeudas.Application/DTOs/OperacionesDtos.cs`, `src/ClubDeudas.Application/Interfaces/IServiciosOperativos.cs`, `src/ClubDeudas.Application/Services/AuditoriaService.cs`, `src/ClubDeudas.Infrastructure/Services/GeneradorPdfEstadoCuenta.cs`, `src/ClubDeudas.Infrastructure/Services/ExportacionService.cs`, `src/ClubDeudas.Infrastructure/Services/SqliteRespaldoService.cs`, `src/ClubDeudas.UI/Pages/Configuracion.razor`, `src/ClubDeudas.UI/Pages/Auditoria.razor`, `src/ClubDeudas.UI/wwwroot/js/clubdeudas.js`, `tests/ClubDeudas.UnitTests/Services/OperacionesHito4Tests.cs`.
- **Validación:** Build Release 0 errores/0 advertencias, 25/25 pruebas unitarias aprobadas y verificación HTTP 200 en `/configuracion`, `/auditoria` y `clubdeudas.js`.
- **Próximo objetivo:** Ejecutar Hito 5 (Empaquetado Android .NET MAUI APK, pruebas E2E de aceptación y guía `docs/DESPLIEGUE.md`).
