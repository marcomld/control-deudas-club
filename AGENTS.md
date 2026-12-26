# Instrucciones de Ejecución Autónoma (Antigravity)

Este documento define las reglas operativas obligatorias para que el agente trabaje de forma autónoma, ordenada y sin perder contexto a lo largo de todos los hitos del proyecto.

---

## 1. Protocolo de Inicio de Sesión (Obligatorio antes de escribir código)

Antes de ejecutar cualquier tarea o escribir código nuevo, **lee siempre en este orden**:
1. `docs/ESTADO_PROYECTO.md` — Verifica en qué hito se quedó el proyecto, qué tareas están completas y cuál es el **Siguiente Paso Inmediato**.
2. `docs/PLAN_HITOS.md` — Revisa los objetivos y criterios de aceptación (*Definition of Done*) del hito actual.
3. `docs/ARQUITECTURA.md` — Respeta estrictamente el modelo de datos, nombres de entidades y reglas de cálculo financiero.
4. `docs/FLUJO_PANTALLAS.md` — Sigue el flujo de navegación y campos definidos para las pantallas.

---

## 2. Reglas de Ingeniería y Calidad

- **Stack obligatorio:** .NET 8, C#, Clean Architecture, Entity Framework Core y UI compartida en Razor Class Library (RCL) para soportar .NET MAUI Blazor Hybrid (APK Android) y Web sin duplicar vistas.
- **Precisión financiera:** Todos los montos monetarios deben usar el tipo `decimal` (nunca `float` ni `double`) con precisión `decimal(18,2)` en base de datos.
- **Inmutabilidad contable:** No eliminar físicamente registros financieros (`Consumo`, `Abono`, `AplicacionAbono`). Si se requiere corregir un error, usar anulación lógica (`Anulado = true`, `MotivoAnulacion`) y registrar el evento en `LogAuditoria`.
- **Cero deuda técnica silenciosa:** Todo cambio en la lógica de saldos, mora o distribución de abonos (FIFO o manual) debe incluir pruebas unitarias en `tests/` que pasen al 100% con `dotnet test`.
- **Idioma del dominio:** Código, comentarios técnicos, documentación y commits en **español** (salvo palabras reservadas o estándares de C#/.NET).

---

## 3. Ciclo Obligatorio de Trabajo por Hito

Para cada hito definido en `docs/PLAN_HITOS.md`:

1. **Crear rama:** `feature/hito-<N>-<nombre-corto>` desde `develop` (o `main` si es Hito 1).
2. **Implementar:** Desarrollar las tareas del hito respetando `docs/ARQUITECTURA.md`.
3. **Validar:** Ejecutar `dotnet build` y `dotnet test`. Ningún hito se considera terminado si fallan la compilación o las pruebas.
4. **Actualizar documentación (PASO CRÍTICO PARA NO PERDER EL HILO):**
   - Actualizar `docs/ESTADO_PROYECTO.md`:
     - Marcar con `[x]` las tareas completadas.
     - Registrar en la **Bitácora de Avance** la fecha, resumen de lo construido, archivos clave creados/modificados y decisiones técnicas tomadas.
     - Actualizar la sección **Siguiente Paso Inmediato** indicando exactamente qué debe hacer el agente en la siguiente iteración.
   - Actualizar `README.md`: cambiar el estado del hito en la tabla de hitos y agregar cualquier comando nuevo de ejecución o compilación.
   - Actualizar `docs/ARQUITECTURA.md`: si durante la implementación se agregó una tabla, campo o servicio nuevo, reflejarlo inmediatamente.
5. **Commit y PR:** Hacer commits atómicos siguiendo Conventional Commits (`feat(hito-1): ...`, `docs(hito-1): actualizar estado del proyecto`). Usar `.github/PULL_REQUEST_TEMPLATE.md` al abrir el PR.
6. **Continuar automáticamente:** Una vez cerrado y documentado el hito actual, pasar al siguiente hito leyendo el "Siguiente Paso Inmediato" recién registrado.

---

## 4. Qué hacer ante ambigüedades

- Si falta un detalle menor de diseño o configuración que no contradice las reglas financieras, **toma la decisión más simple y estándar de .NET**, impleméntala y documéntala en la sección *Decisiones Técnicas* de `docs/ESTADO_PROYECTO.md`.
- Nunca inventes tasas de interés complejas si no se han solicitado: el foco principal del negocio es el **control exacto de saldos de capital (consumos vs. abonos)** y alertas visuales por días de atraso (`En mora`).
