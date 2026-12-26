# Estado del Proyecto (Bitácora Viva)

> **INSTRUCCIÓN PARA EL AGENTE:** Actualiza este archivo al finalizar cada hito o sesión de trabajo. Es tu fuente principal de memoria para continuar automáticamente sin perder el hilo.

## Resumen Actual

- **Hito actual:** Hito 1 — Configuración Base, Solución .NET y Modelo de Datos
- **Estado general:** Inicializado (Documentación lista, pendiente de código)
- **Última actualización:** Inicialización del repositorio

---

## Siguiente Paso Inmediato

1. Crear rama `develop` y rama `feature/hito-1-configuracion-base`.
2. Inicializar la solución `ClubDeudas.sln` con los proyectos de Clean Architecture (`Domain`, `Application`, `Infrastructure`, `UI`, `Web`, `Maui`, `UnitTests`).
3. Implementar las entidades y enums de `docs/ARQUITECTURA.md`, configurar `ClubDeudasDbContext` (SQLite) con auditoría automática y ejecutar la migración inicial.
4. Verificar `dotnet build` y `dotnet test`, y actualizar este archivo al concluir el Hito 1.

---

## Checklist de Progreso por Hito

### Hito 1: Configuración Base y Modelo de Datos
- [ ] Solución `.sln` y estructura Clean Architecture creada
- [ ] Entidades de dominio y enums implementados
- [ ] `ClubDeudasDbContext` + Fluent API + migración SQLite inicial
- [ ] Auditoría automática (`LogAuditoria`) en `SaveChangesAsync`
- [ ] Workflow CI en `.github/workflows/ci.yml`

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

---

## Bitácora de Avance

### [Inicialización] — Repositorio y Documentación Base
- **Resumen:** Creación de `README.md`, `AGENTS.md`, `docs/ARQUITECTURA.md`, `docs/FLUJO_PANTALLAS.md`, `docs/PLAN_HITOS.md`, `docs/ESTADO_PROYECTO.md` y plantillas de GitHub.
- **Próximo objetivo:** Ejecutar Hito 1.
