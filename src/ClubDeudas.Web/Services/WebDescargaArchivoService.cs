using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using Microsoft.JSInterop;

namespace ClubDeudas.Web.Services;

/// <summary>
/// Implementación Web para descargar archivos generados (PDF, CSV, respaldos .db) desde el navegador.
/// </summary>
public class WebDescargaArchivoService : IDescargaArchivoService
{
    private readonly IJSRuntime _js;

    public WebDescargaArchivoService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<ResultadoDescargaArchivoDto> GuardarOCompartirAsync(
        ArchivoExportadoDto archivo,
        CancellationToken cancellationToken = default)
    {
        var base64 = Convert.ToBase64String(archivo.Contenido);
        await _js.InvokeVoidAsync(
            "clubDeudas.descargarArchivoBase64",
            cancellationToken,
            archivo.NombreArchivo,
            archivo.ContentType,
            base64);

        return new ResultadoDescargaArchivoDto(
            $"Archivo descargado en tu navegador: {archivo.NombreArchivo}");
    }
}
