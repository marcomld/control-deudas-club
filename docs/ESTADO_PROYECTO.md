# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 5 — Completado (MVP Cerrado)
- **Estado general:** **MVP Completado** (Hitos 1 a 5 implementados, 26/26 pruebas en verde, Web validado HTTP 200 y APK Android `net8.0-android` compilado en Release)
- **Última actualización:** 2026-12-26

---

## Siguiente Paso Inmediato

- **MVP completado.** Revisar y aprobar el Pull Request final de integración `develop -> main` para publicar la versión `v1.0.0`.
- Opcional (post-MVP):
  1. Configurar secrets de firma Android en GitHub Actions para generar releases firmados de producción automáticamente.
  2. Evaluar sincronización opcional en la nube o recordatorios por WhatsApp en futuras iteraciones.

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
- [x] Integración `ClubDeudas.UI` en `ClubDeudas.Maui` con SQLite local
- [x] Configuración Android APK (ícono, splash, Release)
- [x] Pruebas de aceptación completas
- [x] Guía `docs/DESPLIEGUE.md`

---

## Decisiones Técnicas Registradas

- **Arquitectura multiplataforma:** Se eligió .NET 8 + .NET MAUI Blazor Hybrid + Razor Class Library para reutilizar el 100% de la UI entre Web y Android APK.
- **Modelo contable:** Separación estricta entre `Consumo` y `Abono` vinculados mediante `AplicacionAbono` para soportar pagos parciales, deudas múltiples y distribución FIFO o manual sin pérdida de trazabilidad.
- **Separación de soluciones Web/Core vs. Móvil:** `ClubDeudas.sln` incluye los 6 proyectos multiplataforma (`Domain`, `Application`, `Infrastructure`, `UI`, `Web`, `UnitTests`) para compilación rápida y pruebas en cualquier entorno .NET 8; `ClubDeudas.Mobile.sln` agrega `src/ClubDeudas.Maui` para compilación Android.
- **SDK fijado:** Se agregó `global.json` fijando .NET 8 (`8.0.100`, `rollForward: latestFeature`) para reproducibilidad.
- **Eliminación restringida en BD:** Todas las llaves foráneas financieras usan `DeleteBehavior.Restrict` para proteger la inmutabilidad contable.
- **Abstracción de reloj (`IRelojSistema`):** Permite pruebas unitarias deterministas de días de mora y métricas diarias/mensuales.
- **Integridad en anulación de consumos:** Un consumo con abonos activos aplicados no puede anularse directamente hasta anular primero sus abonos asociados, evitando dinero huérfano o saldos inconsistentes. Al anular un abono, los saldos de los consumos afectados se recalculan desde `MontoTotal - SUM(AplicacionAbono activas)`.
- **Interactividad RCL compatible con Web y MAUI:** En `ClubDeudas.Web`, `@rendermode="InteractiveServer"` se aplica a nivel de `Routes` en `App.razor` junto con `.AddAdditionalAssemblies(...)` en `Program.cs`, manteniendo todos los componentes de `ClubDeudas.UI` libres de atributos específicos de ASP.NET Core para su uso directo en .NET MAUI Blazor Hybrid.
- **Generación PDF 1.4 pura sin dependencias nativas:** `GeneradorPdfEstadoCuenta` produce documentos PDF 1.4 multi-página con `WinAnsiEncoding` (tildes y ñ) sin librerías nativas Skia/C++, garantizando compatibilidad 100% idéntica en Linux, Windows, macOS y Android APK.
- **Respaldo y restauración segura SQLite:** `SqliteRespaldoService` utiliza `SqliteConnection.BackupDatabase` para copias en caliente sin corrupción y valida encabezado SQLite 3, `PRAGMA integrity_check` y presencia de tablas antes de reemplazar la base activa.
- **Empaquetado Android Release:** `ClubDeudas.Maui.csproj` genera formato `.apk` (`<AndroidPackageFormat>apk</AndroidPackageFormat>`) con `PublishTrimmed=false` para preservar la reflexión de EF Core y Blazor WebView en Android.

---

## Bitácora de Avance

### [Inicialización] — Repositorio y Documentación Base
- **Resumen:** Creación de `README.md`, `AGENTS.md`, `docs/ARQUITECTURA.md`, `docs/FLUJO_PANTALLAS.md`, `docs/PLAN_HITOS.md`, `docs/ESTADO_PROYECTO.md` y plantillas de GitHub.

### [2026-12-26] — Hito 1: Configuración Base, Solución .NET y Modelo de Datos
- **Resumen:** Organización documental, solución Clean Architecture .NET 8, entidades/enums del dominio, `ClubDeudasDbContext` (SQLite + Fluent API + migración `InitialCreate`), auditoría automática y CI.
- **Validación:** Build Release 0 errores/0 advertencias; 3/3 pruebas aprobadas.

### [2026-12-26] — Hito 2: Motor Financiero de Consumos, Abonos y Saldos
- **Resumen:** Servicios financieros completos (`ClienteService`, `ConsumoService`, `AbonoService`, `DashboardService`, `ConfiguracionService`) con FIFO, Manual, vista previa, bloqueo de sobrepagos y anulación lógica con recálculo.
- **Validación:** Build Release 0 errores/0 advertencias; 21/21 pruebas aprobadas.

### [2026-12-26] — Hito 3: Interfaz de Usuario MVP (Blazor RCL Compartida)
- **Resumen:** Layout mobile-first y pantallas Dashboard, Directorio de Clientes, Detalle/Historial, Nuevo Consumo y Nuevo Abono compartidas en `ClubDeudas.UI` y conectadas en `ClubDeudas.Web`.
- **Validación:** Build Release 0 advertencias; 21/21 pruebas y HTTP 200 en todas las rutas Web.

### [2026-12-26] — Hito 4: Auditoría, Configuración, Respaldos y Exportación
- **Resumen:** `AuditoriaService`, `ExportacionService` (PDF 1.4 multi-página y CSV UTF-8 BOM), `SqliteRespaldoService`, pantalla `/configuracion`, visor `/auditoria` y descarga directa desde `ClienteDetalle`.
- **Validación:** Build Release 0 errores/0 advertencias; 25/25 pruebas y HTTP 200 en `/configuracion`, `/auditoria` y `clubdeudas.js`.

### [2026-12-26] — Hito 5: Empaquetado Android (.NET MAUI APK), Pruebas Finales y Cierre
- **Resumen:** Se completó el host móvil `ClubDeudas.Maui` integrando `ClubDeudas.UI` con `BlazorWebView`, SQLite local en `FileSystem.AppDataDirectory`, ícono SVG, splash screen SVG, manifiesto y actividades Android, perfil Release APK, prueba integral E2E (`FlujoAceptacionClubTests`), job CI de compilación Android APK y guía `docs/DESPLIEGUE.md`.
- **Archivos clave:** `src/ClubDeudas.Maui/*`, `tests/ClubDeudas.UnitTests/Integration/FlujoAceptacionClubTests.cs`, `docs/DESPLIEGUE.md`, `.github/workflows/ci.yml`.
- **Validación:**
  - `dotnet build ClubDeudas.sln --configuration Release`: 0 errores, 0 advertencias.
  - `dotnet test ClubDeudas.sln --configuration Release`: 26/26 pruebas aprobadas (incluyendo aceptación E2E completa).
  - `dotnet publish src/ClubDeudas.Maui/ClubDeudas.Maui.csproj -f net8.0-android -c Release`: compilación exitosa generando `com.clubnutricion.deudas.apk` y `com.clubnutricion.deudas-Signed.apk`.
- **Estado:** MVP Completado.

### [2026-12-26] — Corrección v1.0.1: Exportación y Compartición Nativa de Archivos en Android
- **Resumen:** Se introdujo `IDescargaArchivoService` (`WebDescargaArchivoService` en Web y `MauiDescargaArchivoService` en Android) para reemplazar la descarga `blob:` ignorada por Android WebView. En Android 10+ guarda PDF, CSV y respaldos `.db` en `Descargas/ClubDeudas` vía `MediaStore` (sin permisos adicionales) y abre el diálogo nativo Compartir/Abrir (`Share.Default.RequestAsync`). Además se normalizaron nombres de archivo sin tildes y se incrementó la versión del APK a `1.0.1` (`ApplicationVersion = 2`).
- **Validación:** Build Release 0 advertencias, 26/26 pruebas aprobadas y publicación real de `com.clubnutricion.deudas-Signed.apk`.

### [2026-12-26] — Mejora v1.0.2: Gestión Segura de Archivado, Reactivación y Eliminación de Clientes
- **Resumen:** Se agregaron `ReactivarAsync` y `EliminarDefinitivamenteAsync` en `ClienteService`, filtro `Mostrar clientes archivados` en `/clientes`, acción `Eliminar` en `/auditoria`, y modal seguro **Archivar o Eliminar Cliente** en `ClienteDetalle.razor`. Reglas estrictas: bloquea archivar/eliminar si `SaldoPendiente > 0`; permite archivar (reversible) cuando `SaldoPendiente == 0` preservando historial contable; restringe la eliminación física únicamente a clientes con 0 consumos y 0 abonos exigiendo escribir `ELIMINAR` y registrando el evento en `LogAuditoria`.
- **Validación:** Build Release 0 advertencias, 28/28 pruebas aprobadas y compilación Release `net8.0-android` v1.0.2.
