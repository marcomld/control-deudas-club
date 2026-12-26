# Flujo de Pantallas y Experiencia de Usuario (MVP)

El flujo está diseñado para registrar ventas y abonos en menos de 15 segundos desde el teléfono móvil o navegador, manteniendo claridad total sobre las deudas.

---

## Mapa de Navegación

```text
[ 1. Dashboard Principal ]
        │
        ├──> Botón rápido "+ Nuevo Consumo" ──> [ 3A. Registro de Consumo (con abono opcional) ]
        ├──> Botón rápido "+ Nuevo Abono"   ──> [ 3B. Registro de Abono (FIFO o específico) ]
        └──> Navegación "Clientes" / Alerta ──> [ 2. Directorio de Clientes ]
                                                        │
                                                        └──> Tap en Cliente ──> [ 2B. Detalle e Historial del Cliente ]
                                                                                        ├──> "+ Consumo" (preseleccionado)
                                                                                        ├──> "+ Abono" (preseleccionado)
                                                                                        └──> "Exportar Estado de Cuenta (PDF/CSV)"
```

---

## Pantalla 1: Dashboard Principal

**Propósito:** Visibilidad inmediata de la salud financiera del club.

- **Tarjetas KPI principales:**
  - **Total por Cobrar:** Suma de saldos pendientes de todos los clientes.
  - **Cobrado Hoy:** Suma de abonos registrados en la fecha actual.
  - **Cobrado este Mes:** Suma de abonos del mes en curso.
- **Sección de Alertas Rápidas:**
  - Lista compacta de clientes `En mora` (con días de atraso y monto pendiente). Al tocar uno, abre directamente su historial.
- **Acciones Flotantes / Rápidas:**
  - `+ Registrar Consumo`
  - `+ Registrar Abono`

---

## Pantalla 2: Directorio de Clientes

**Propósito:** Buscar clientes rápido y filtrar por estado de pago.

- **Barra de búsqueda:** Filtrado instantáneo por nombre o teléfono.
- **Filtros rápidos (Chips):** `Todos` | `Con deuda` | `En mora` | `Al día`.
- **Lista de Clientes:** Cada tarjeta muestra:
  - Nombre del cliente
  - Badge de estado (`Al día` verde, `Pendiente` ámbar, `En mora` rojo)
  - Saldo pendiente actual (destacado)
  - Fecha del último movimiento
- **Botón `+ Nuevo Cliente`:** Modal o formulario simple (Nombre, Teléfono opcional, Notas opcionales).

### Pantalla 2B: Detalle e Historial del Cliente

- **Encabezado:** Nombre, teléfono, estado y **Saldo Pendiente Total** en grande.
- **Botones de acción directa:** `+ Consumo` y `+ Abono` (con el cliente ya preseleccionado).
- **Pestaña / Vista de Deudas Activas:** Lista de consumos con saldo > 0 (fecha, monto original, saldo restante, nota).
- **Historial Cronológico de Movimientos:** Línea de tiempo unificada (orden descendente por fecha) que distingue claramente:
  - **Consumo** (rojo/neutro, suma a deuda, muestra nota).
  - **Abono** (verde, resta de deuda, muestra método de pago, nota y a qué consumo(s) se aplicó).
  - Opción de **Anular** movimiento con confirmación y motivo obligatorio.

---

## Pantalla 3: Registro de Movimientos

### 3A. Registrar Consumo (Venta)
1. **Cliente:** Selector con búsqueda (o preseleccionado).
2. **Fecha:** Por defecto fecha y hora actual (editable).
3. **Monto del Consumo:** Campo numérico obligatorio (> 0).
4. **¿Pagó algo hoy? (Abono inicial opcional):**
   - Campo `Monto abonado ahora` (por defecto `0`, con botón rápido `"Pagar todo"`).
   - Método de pago (`Efectivo`, `Transferencia`, `Otro`) si el monto > 0.
   - Cálculo en vivo: `"Saldo pendiente de este consumo: $X.XX"`.
5. **Nota / Comentario:** Campo opcional (ej. *"Batido + té, quedó en pagar el viernes"*).
6. **Botón Guardar:** Crea el `Consumo` y, si abonó algo, crea automáticamente el `Abono` y su `AplicacionAbono`.

### 3B. Registrar Abono (Pago a deuda)
1. **Cliente:** Selector con búsqueda (muestra su saldo pendiente actual).
2. **Fecha:** Por defecto hoy (editable).
3. **Monto del Abono:** Campo numérico obligatorio (> 0 y <= saldo pendiente del cliente). Botón rápido `"Liquidar todo"`.
4. **Método de Pago:** `Efectivo` | `Transferencia` | `Otro`.
5. **Modo de Aplicación:**
   - **Automático (Deuda más antigua - FIFO)** *(seleccionado por defecto)*: Muestra vista previa de qué deudas se cubrirán y cuánto quedará de saldo.
   - **Elegir deuda específica:** Permite seleccionar una o varias deudas pendientes y asignar el monto a cada una.
6. **Nota / Comentario:** Campo opcional.
7. **Botón Guardar:** Registra el `Abono`, genera las `AplicacionAbono` y actualiza los saldos de los consumos afectados.
