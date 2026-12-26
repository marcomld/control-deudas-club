# Plan de Desarrollo por Hitos

Cada hito tiene entregables concretos y criterios de aceptación verificables (*Definition of Done*). El agente debe completar un hito, validar pruebas y actualizar `docs/ESTADO_PROYECTO.md` antes de iniciar el siguiente.

---

## Hito 1: Configuración Base, Solución .NET y Modelo de Datos
**Objetivo:** Dejar la solución compilando con Clean Architecture, EF Core configurado y base de datos lista.

- **Tareas:**
  1. Crear solución `ClubDeudas.sln` y proyectos: `Domain`, `Application`, `Infrastructure`, `UI` (RCL), `Web`, `Maui` y `UnitTests`.
  2. Implementar entidades de dominio (`Cliente`, `Consumo`, `Abono`, `AplicacionAbono`, `ConfiguracionSistema`, `LogAuditoria`) y enums en `ClubDeudas.Domain`.
  3. Configurar `ClubDeudasDbContext` en `ClubDeudas.Infrastructure` con Fluent API (`decimal(18,2)`, relaciones, índices por `ClienteId` y fechas) y migración inicial para SQLite.
  4. Configurar interceptación o sobrescritura de `SaveChangesAsync` para auditoría automática en `LogAuditoria`.
  5. Configurar workflow básico de CI en `.github/workflows/ci.yml` (`dotnet restore`, `dotnet build`, `dotnet test`).
- **Definition of Done:**
  - `dotnet build` y `dotnet test` pasan sin errores.
  - Migración inicial creada y base de datos SQLite generada en pruebas.
  - `docs/ESTADO_PROYECTO.md` actualizado.

---

## Hito 2: Motor Financiero de Consumos, Abonos y Saldos
**Objetivo:** Implementar toda la lógica de negocio del MVP con cobertura estricta de pruebas unitarias.

- **Tareas:**
  1. Servicios/Casos de uso de `Cliente` (crear, editar, listar con saldo calculado, filtrar por estado `AlDia` / `Pendiente` / `EnMora`, obtener historial detallado).
  2. Servicio de `Consumo`: registrar consumo con pago inicial opcional (creando `Abono` + `AplicacionAbono` en transacción atómica) y anulación lógica con motivo.
  3. Servicio de `Abono`:
     - Distribución automática **FIFO** (aplicar a consumos más antiguos primero).
     - Distribución **Manual** (aplicar a consumos específicos elegidos por el usuario).
     - Validación que impida abonos <= 0 o superiores a la deuda pendiente.
     - Anulación lógica de abono revirtiendo saldos de los consumos afectados.
  4. Servicio de `Dashboard`: cálculo de Total por Cobrar, Cobrado Hoy, Cobrado Mes y lista de clientes en mora.
  5. Suite de pruebas unitarias cubriendo todos los escenarios reales (venta con pago parcial, abono pequeño que cubre parcialmente la deuda 1, abono que liquida deuda 1 y reduce deuda 2, consumo + pago del día sin tocar deuda anterior, anulaciones).
- **Definition of Done:**
  - 100% de pruebas unitarias financieras pasando.
  - Reglas de `docs/ARQUITECTURA.md` verificadas.
  - `docs/ESTADO_PROYECTO.md` actualizado.

---

## Hito 3: Interfaz de Usuario MVP (Blazor RCL Compartida)
**Objetivo:** Construir las 3 pantallas principales definidas en `docs/FLUJO_PANTALLAS.md` con diseño responsivo mobile-first.

- **Tareas:**
  1. Layout principal responsivo (barra inferior en móvil / menú lateral en escritorio) con paleta limpia y legible.
  2. **Pantalla Dashboard:** KPIs (Total por cobrar, Cobrado hoy, Cobrado mes), lista de alertas en mora y botones de acción rápida.
  3. **Pantalla Directorio de Clientes y Detalle:** Buscador, chips de filtro (`Todos`, `Con deuda`, `En mora`, `Al día`), modal de creación/edición de cliente, vista de historial cronológico con notas y acciones de anulación.
  4. **Pantallas de Registro:**
     - Formulario de Consumo con cálculo en vivo del saldo pendiente si hay abono inicial.
     - Formulario de Abono con selector FIFO vs. Manual y vista previa de aplicación.
  5. Validar que la UI funcione idénticamente en `ClubDeudas.Web`.
- **Definition of Done:**
  - Flujo completo navegable y funcional en Web.
  - Validaciones visuales en formularios y mensajes de confirmación claros.
  - `docs/ESTADO_PROYECTO.md` actualizado.

---

## Hito 4: Auditoría, Configuración, Respaldos y Exportación
**Objetivo:** Completar requerimientos no funcionales clave para uso diario confiable en el club.

- **Tareas:**
  1. Pantalla de Configuración (`NombreClub`, `DiasUmbralMora`, `MonedaSimbolo`).
  2. Exportación de Estado de Cuenta de un cliente a **PDF** y listado de movimientos a **CSV**.
  3. Herramienta de respaldo y restauración local de la base de datos SQLite (exportar/importar archivo `.db`).
  4. Vista de consulta de `LogAuditoria` para revisar anulaciones y cambios históricos.
- **Definition of Done:**
  - Exportación PDF/CSV probada y legible.
  - Respaldo local funcionando sin corrupción de datos.
  - `docs/ESTADO_PROYECTO.md` actualizado.

---

## Hito 5: Empaquetado Android (.NET MAUI APK), Pruebas Finales y Cierre
**Objetivo:** Dejar lista la compilación móvil Android y la documentación de despliegue.

- **Tareas:**
  1. Verificar integración completa de `ClubDeudas.UI` dentro de `ClubDeudas.Maui` con almacenamiento SQLite en `FileSystem.AppDataDirectory`.
  2. Configurar ícono de app, splash screen, nombre de paquete y perfil de compilación Release para Android APK.
  3. Pruebas integrales de extremo a extremo (E2E / aceptación) sobre los casos de uso del club.
  4. Documentar guía paso a paso en `docs/DESPLIEGUE.md` para generar el APK firmado y ejecutar la versión Web.
- **Definition of Done:**
  - Proyecto MAUI compila para Android (`net8.0-android`).
  - Documentación completa y sincronizada.
  - `docs/ESTADO_PROYECTO.md` marcado como MVP Completado.
