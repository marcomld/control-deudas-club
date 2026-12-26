using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Application.DTOs;

public sealed record AplicacionManualItem(
    Guid ConsumoId,
    decimal MontoAplicado);

public sealed record RegistrarAbonoRequest(
    Guid ClienteId,
    DateTime FechaAbono,
    decimal MontoTotal,
    MetodoPago MetodoPago = MetodoPago.Efectivo,
    ModoAplicacionAbono ModoAplicacion = ModoAplicacionAbono.FIFO,
    string? Nota = null,
    IReadOnlyList<AplicacionManualItem>? AplicacionesManuales = null);

public sealed record VistaPreviaAplicacionDto(
    Guid ConsumoId,
    DateTime FechaConsumo,
    string? NotaConsumo,
    decimal SaldoActual,
    decimal MontoAAplicar,
    decimal SaldoResultante);

public sealed record RegistrarAbonoResult(
    Guid AbonoId,
    decimal MontoTotal,
    decimal SaldoPendienteClienteRestante,
    IReadOnlyList<VistaPreviaAplicacionDto> Aplicaciones);
