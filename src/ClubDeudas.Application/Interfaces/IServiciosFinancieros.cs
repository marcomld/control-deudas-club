using ClubDeudas.Application.DTOs;

namespace ClubDeudas.Application.Interfaces;

public interface IClienteService
{
    Task<IReadOnlyList<ClienteResumenDto>> ObtenerListaAsync(
        FiltroClientesRequest? filtro = null,
        CancellationToken cancellationToken = default);

    Task<ClienteDetalleDto> ObtenerDetalleAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<Guid> CrearAsync(
        CrearClienteRequest request,
        CancellationToken cancellationToken = default);

    Task ActualizarAsync(
        ActualizarClienteRequest request,
        CancellationToken cancellationToken = default);

    Task DesactivarAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task ReactivarAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task EliminarDefinitivamenteAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);
}

public interface IConsumoService
{
    Task<RegistrarConsumoResult> RegistrarAsync(
        RegistrarConsumoRequest request,
        CancellationToken cancellationToken = default);

    Task AnularAsync(
        AnularMovimientoRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAbonoService
{
    Task<IReadOnlyList<VistaPreviaAplicacionDto>> CalcularVistaPreviaFifoAsync(
        Guid clienteId,
        decimal montoAbono,
        CancellationToken cancellationToken = default);

    Task<RegistrarAbonoResult> RegistrarAsync(
        RegistrarAbonoRequest request,
        CancellationToken cancellationToken = default);

    Task AnularAsync(
        AnularMovimientoRequest request,
        CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardResumenDto> ObtenerResumenAsync(
        CancellationToken cancellationToken = default);
}

public interface IConfiguracionService
{
    Task<ConfiguracionSistemaDto> ObtenerAsync(
        CancellationToken cancellationToken = default);

    Task ActualizarAsync(
        ConfiguracionSistemaDto request,
        CancellationToken cancellationToken = default);
}
