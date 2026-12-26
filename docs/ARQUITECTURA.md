# Arquitectura Técnica y Modelo de Datos

## 1. Visión Arquitectónica

El sistema sigue **Clean Architecture** orientada a compartir el 100% de la lógica de negocio y la interfaz de usuario entre la aplicación móvil (Android APK) y la versión Web mediante **.NET MAUI Blazor Hybrid**.

```text
src/
├── ClubDeudas.Domain/           # Entidades, Value Objects, Enums, Reglas de dominio puras
├── ClubDeudas.Application/      # Casos de uso (Servicios/CQRS), DTOs, Validadores, Interfaces
├── ClubDeudas.Infrastructure/   # EF Core DbContext, Repositorios, SQLite/SQL Server, Auditoría, Exportación PDF/CSV
├── ClubDeudas.UI/               # Razor Class Library (RCL): Componentes, Páginas Blazor, CSS compartido
├── ClubDeudas.Maui/             # Host nativo .NET MAUI Blazor Hybrid (genera APK Android)
└── ClubDeudas.Web/              # Host Web Blazor (acceso desde navegador)
tests/
└── ClubDeudas.UnitTests/        # Pruebas unitarias de saldos, distribución FIFO/manual y estados
```

---

## 2. Reglas de Negocio Financieras (Núcleo del Sistema)

El problema central del club de nutrición es gestionar clientes que mezclan consumos nuevos con pagos parciales de deudas anteriores. Para evitar desfaces:

1. **Separación Consumo vs. Abono:**
   - Todo **Consumo** (venta de productos/servicios) genera un cargo (`MontoTotal`).
   - Todo dinero que entrega el cliente se registra como un **Abono** (`MontoPagado`).
   - Si el cliente paga algo en el mismo momento del consumo, el sistema crea el `Consumo` y automáticamente registra un `Abono` vinculado a ese consumo por el monto entregado.

2. **Cálculo del Saldo:**
   - **Saldo de un Consumo** = `Consumo.MontoTotal - SUM(AplicacionAbono.MontoAplicado)` (excluyendo registros anulados).
   - **Saldo Total del Cliente** = `SUM(Saldo de todos sus Consumos activos)`.
   - Un cliente nunca depende de un campo "saldo" editado a mano; el saldo siempre es auditable y recalculable a partir de sus consumos y aplicaciones de abonos.

3. **Distribución de Abonos (Cómo se aplica un pago):**
   - **Modo Automático (FIFO - por defecto):** Cuando el cliente entrega un abono sin indicar una deuda específica (ej. abono pequeño semanal), el sistema aplica el monto empezando por el consumo pendiente más antiguo (`FechaConsumo ASC`) hasta agotar el monto del abono.
   - **Modo Específico (Manual):** El operador puede elegir aplicar el abono directamente al consumo del día o a una deuda concreta (ej. "paga lo de hoy y abona $5 a la deuda de la semana pasada").
   - **Saldo a favor (opcional/controlado):** Si un abono supera la deuda total del cliente, el sistema debe advertir al usuario y, si se permite, registrar el excedente como `SaldoAFavor` (o bloquear sobrepagos según configuración). Para el MVP: **bloquear sobrepago mayor a la deuda total** con un mensaje claro, salvo que se registre primero el consumo del día.

4. **Estados de Consumo y Cliente:**
   - **Estado de Consumo:**
     - `Pagado`: `SaldoPendiente == 0`
     - `Parcial`: `0 < SaldoPendiente < MontoTotal`
     - `Pendiente`: `SaldoPendiente == MontoTotal`
     - `Anulado`: Cancelado lógicamente con motivo.
   - **Estado del Cliente:**
     - `AlDia`: `SaldoTotal == 0`
     - `Pendiente`: `SaldoTotal > 0` y ningún consumo supera el umbral de mora.
     - `EnMora`: `SaldoTotal > 0` y existe al menos un consumo con saldo pendiente cuya antigüedad supera `DiasUmbralMora` (valor por defecto configurable: **7 días**).

---

## 3. Modelo de Datos (Entidades Principales)

### `Cliente`
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `Guid` (PK) | Identificador único |
| `NombreCompleto` | `string(150)` | Nombre del cliente (obligatorio) |
| `Telefono` | `string(25)?` | Teléfono / WhatsApp opcional |
| `Notas` | `string(500)?` | Observaciones generales del cliente |
| `Activo` | `bool` | Soft-delete (default: `true`) |
| `FechaCreacion` | `DateTime` | Fecha de alta UTC |

### `Consumo` (Cuenta por Cobrar / Cargo)
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `Guid` (PK) | Identificador único |
| `ClienteId` | `Guid` (FK) | Referencia a `Cliente` |
| `FechaConsumo` | `DateTime` | Fecha y hora del consumo |
| `MontoTotal` | `decimal(18,2)` | Valor total de la venta (> 0) |
| `SaldoPendiente` | `decimal(18,2)` | Monto restante por cobrar (>= 0) |
| `Estado` | `EstadoConsumo` | `Pendiente`, `Parcial`, `Pagado`, `Anulado` |
| `Nota` | `string(500)?` | Detalle de productos o acuerdo especial |
| `Anulado` | `bool` | Marca de anulación lógica |
| `MotivoAnulacion` | `string(300)?` | Obligatorio si `Anulado == true` |

### `Abono` (Ingreso de Dinero)
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `Guid` (PK) | Identificador único |
| `ClienteId` | `Guid` (FK) | Referencia a `Cliente` |
| `FechaAbono` | `DateTime` | Fecha y hora del pago |
| `MontoTotal` | `decimal(18,2)` | Dinero recibido (> 0) |
| `MetodoPago` | `MetodoPago` | `Efectivo`, `Transferencia`, `Otro` |
| `ModoAplicacion` | `ModoAplicacionAbono` | `FIFO`, `Manual` |
| `Nota` | `string(500)?` | Comentario del pago o acuerdo |
| `Anulado` | `bool` | Marca de anulación lógica |
| `MotivoAnulacion` | `string(300)?` | Obligatorio si `Anulado == true` |

### `AplicacionAbono` (Tabla puente de trazabilidad exacta)
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `Guid` (PK) | Identificador único |
| `AbonoId` | `Guid` (FK) | Referencia a `Abono` |
| `ConsumoId` | `Guid` (FK) | Referencia a `Consumo` |
| `MontoAplicado` | `decimal(18,2)` | Porción del abono aplicada a este consumo (> 0) |
| `FechaAplicacion` | `DateTime` | Timestamp de aplicación |

### `ConfiguracionSistema`
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `int` (PK) | Singleton (`1`) |
| `NombreClub` | `string(120)` | Nombre del club de nutrición |
| `DiasUmbralMora` | `int` | Días para marcar cliente en mora (default: `7`) |
| `MonedaSimbolo` | `string(5)` | Símbolo de moneda (default: `$`) |

### `LogAuditoria`
| Campo | Tipo | Descripción |
| :--- | :--- | :--- |
| `Id` | `Guid` (PK) | Identificador único |
| `Entidad` | `string(100)` | Ej. `Consumo`, `Abono`, `Cliente` |
| `EntidadId` | `string(50)` | Id del registro afectado |
| `Accion` | `string(30)` | `Crear`, `Actualizar`, `Anular` |
| `DetalleJson` | `string` | Snapshot antes/después del cambio |
| `FechaUtc` | `DateTime` | Momento exacto del evento |

---

## 4. Requerimientos No Funcionales

- **Offline-first:** La app MAUI debe operar localmente con SQLite sin depender de internet para registrar consumos o abonos.
- **Respaldos:** Permitir exportar/importar copia de seguridad de la base de datos o exportar reportes en CSV/PDF.
- **Validaciones:** Impedir montos negativos, montos en cero o abonos que excedan la deuda pendiente del cliente.
- **Auditoría:** Todo movimiento financiero y anulación queda registrado automáticamente en `LogAuditoria` desde `DbContext.SaveChangesAsync()`.
- **Diseño Responsivo:** Interfaz optimizada primero para pantalla móvil (uso con una sola mano en el club) y adaptable a navegador de escritorio.

---

## 5. Servicios de Aplicación e Infraestructura

- **`IClienteService` / `ClienteService`:** Gestión de clientes, cálculo en tiempo real de saldo y estado (`AlDia`, `Pendiente`, `EnMora`), filtros (incluyendo archivados), historial cronológico unificado, archivado/reactivación (con saldo `$0.00`) y eliminación definitiva restringida exclusivamente a clientes sin movimientos financieros.
- **`IConsumoService` / `ConsumoService`:** Registro atómico de consumos con abono inicial opcional y anulación lógica validando ausencia de abonos activos.
- **`IAbonoService` / `AbonoService`:** Distribución automática **FIFO** y **Manual**, vista previa FIFO, bloqueo de sobrepagos y anulación lógica con recálculo de saldos.
- **`IDashboardService` / `DashboardService`:** Indicadores del club (`TotalPorCobrar`, `CobradoHoy`, `CobradoMes`) y alertas priorizadas de clientes en mora.
- **`IConfiguracionService` / `ConfiguracionService`:** Administración del registro singleton `ConfiguracionSistema`.
- **`IAuditoriaService` / `AuditoriaService`:** Consulta filtrable de `LogAuditoria` (por entidad, acción y rango de fechas).
- **`IExportacionService` / `ExportacionService`:** Generación de Estado de Cuenta en **PDF 1.4** (sin dependencias nativas, compatible con Android) y movimientos en **CSV UTF-8 con BOM**.
- **`IRespaldoService` / `SqliteRespaldoService`:** Copia en caliente mediante `SqliteConnection.BackupDatabase` y restauración validada con `PRAGMA integrity_check` y verificación de esquema.
- **`IDescargaArchivoService`:** Abstracción por plataforma para guardar/compartir exportaciones PDF, CSV y respaldos `.db` (`WebDescargaArchivoService` vía navegador y `MauiDescargaArchivoService` guardando en `Descargas/ClubDeudas` mediante `MediaStore` + menú nativo Compartir/Abrir en Android).

