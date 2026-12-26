using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Application.DTOs;

public sealed record ConsumoDto(
    Guid Id,
    Guid ClienteId,
    DateTime FechaConsumo,
    decimal MontoTotal,
    decimal SaldoPendiente,
    EstadoConsumo Estado,
    string? Nota,
    bool Anulado,
    string? MotivoAnulacion,
    int DiasAntiguedad);

public sealed record RegistrarConsumoRequest(
    Guid ClienteId,
    DateTime FechaConsumo,
    decimal MontoTotal,
    decimal MontoAbonoInicial = 0m,
    MetodoPago MetodoPagoInicial = MetodoPago.Efectivo,
    string? Nota = null,
    string? NotaAbonoInicial = null);

public sealed record RegistrarConsumoResult(
    Guid ConsumoId,
    Guid? AbonoInicialId,
    decimal SaldoPendienteConsumo,
    EstadoConsumo EstadoConsumo);

public sealed record AnularMovimientoRequest(
    Guid Id,
    string MotivoAnulacion);
