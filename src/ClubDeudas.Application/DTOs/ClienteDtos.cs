using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Application.DTOs;

public enum FiltroEstadoCliente
{
    Todos = 0,
    ConDeuda = 1,
    EnMora = 2,
    AlDia = 3
}

public sealed record FiltroClientesRequest(
    string? Busqueda = null,
    FiltroEstadoCliente Estado = FiltroEstadoCliente.Todos,
    bool IncluirInactivos = false);

public sealed record CrearClienteRequest(
    string NombreCompleto,
    string? Telefono = null,
    string? Notas = null);

public sealed record ActualizarClienteRequest(
    Guid Id,
    string NombreCompleto,
    string? Telefono = null,
    string? Notas = null,
    bool Activo = true);

public sealed record ClienteResumenDto(
    Guid Id,
    string NombreCompleto,
    string? Telefono,
    string? Notas,
    bool Activo,
    decimal SaldoPendiente,
    EstadoCliente Estado,
    int DiasAtrasoMaximo,
    DateTime? UltimoMovimientoFecha,
    int CantidadDeudasActivas);

public sealed record DetalleAplicacionDto(
    Guid ConsumoId,
    DateTime FechaConsumo,
    string? NotaConsumo,
    decimal MontoAplicado);

public sealed record MovimientoHistorialDto(
    Guid Id,
    string Tipo,
    DateTime Fecha,
    decimal Monto,
    decimal? SaldoPendiente,
    EstadoConsumo? EstadoConsumo,
    MetodoPago? MetodoPago,
    ModoAplicacionAbono? ModoAplicacion,
    string? Nota,
    bool Anulado,
    string? MotivoAnulacion,
    IReadOnlyList<DetalleAplicacionDto> DetallesAplicacion);

public sealed record ClienteDetalleDto(
    Guid Id,
    string NombreCompleto,
    string? Telefono,
    string? Notas,
    bool Activo,
    DateTime FechaCreacion,
    decimal SaldoPendiente,
    EstadoCliente Estado,
    int DiasAtrasoMaximo,
    bool TieneMovimientos,
    IReadOnlyList<ConsumoDto> DeudasActivas,
    IReadOnlyList<MovimientoHistorialDto> HistorialMovimientos);
