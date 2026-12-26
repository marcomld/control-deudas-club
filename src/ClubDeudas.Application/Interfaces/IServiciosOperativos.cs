using ClubDeudas.Application.DTOs;

namespace ClubDeudas.Application.Interfaces;

public interface IAuditoriaService
{
    Task<IReadOnlyList<LogAuditoriaDto>> ConsultarAsync(
        FiltroAuditoriaRequest? filtro = null,
        CancellationToken cancellationToken = default);
}

public interface IExportacionService
{
    Task<ArchivoExportadoDto> ExportarEstadoCuentaPdfAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default);

    Task<ArchivoExportadoDto> ExportarMovimientosCsvAsync(
        Guid? clienteId = null,
        CancellationToken cancellationToken = default);
}

public interface IRespaldoService
{
    Task<ArchivoExportadoDto> ExportarBaseDatosAsync(
        CancellationToken cancellationToken = default);

    Task RestaurarBaseDatosAsync(
        byte[] contenidoDb,
        CancellationToken cancellationToken = default);
}

public interface IDescargaArchivoService
{
    Task<ResultadoDescargaArchivoDto> GuardarOCompartirAsync(
        ArchivoExportadoDto archivo,
        CancellationToken cancellationToken = default);
}
