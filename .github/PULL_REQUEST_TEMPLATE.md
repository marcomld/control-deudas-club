## Descripción del Cambio

Describe brevemente qué implementa o corrige este Pull Request.

- **Hito relacionado:** (Ej. Hito 1 / Hito 2)
- **Issue relacionado:** Closes #

## Tipo de Cambio

- [ ] Nueva funcionalidad (`feat`)
- [ ] Corrección de error (`fix`)
- [ ] Refactorización / Infraestructura (`refactor` / `chore`)
- [ ] Documentación (`docs`)
- [ ] Pruebas (`test`)

## Checklist de Verificación (Obligatorio)

- [ ] El proyecto compila sin errores (`dotnet build`).
- [ ] Todas las pruebas unitarias pasan (`dotnet test`).
- [ ] Si se modificó lógica financiera (saldos, consumos, abonos FIFO/manual, mora), se agregaron/actualizaron pruebas unitarias.
- [ ] Se validaron entradas (sin montos negativos, ceros ni sobrepagos indebidos).
- [ ] Los cambios financieros respetan inmutabilidad y registran auditoría (`LogAuditoria`).
- [ ] **Documentación sincronizada:** Se actualizó `docs/ESTADO_PROYECTO.md` (y `README.md` / `docs/ARQUITECTURA.md` si aplica).
