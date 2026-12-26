using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;

#if ANDROID
using Android.Content;
using Android.Provider;
#endif

namespace ClubDeudas.Maui.Services;

/// <summary>
/// Implementación nativa .NET MAUI para guardar archivos en Descargas/ClubDeudas (Android)
/// y abrir el menú nativo Compartir/Abrir del sistema.
/// </summary>
public class MauiDescargaArchivoService : IDescargaArchivoService
{
    public async Task<ResultadoDescargaArchivoDto> GuardarOCompartirAsync(
        ArchivoExportadoDto archivo,
        CancellationToken cancellationToken = default)
    {
        var mimeLimpio = ObtenerMimeSinParametros(archivo.ContentType);

        // 1. Guardar copia en caché para compartir/abrir de inmediato vía FileProvider nativo de MAUI
        var rutaCache = Path.Combine(FileSystem.CacheDirectory, archivo.NombreArchivo);
        await File.WriteAllBytesAsync(rutaCache, archivo.Contenido, cancellationToken);

        // 2. Guardar copia permanente en la carpeta pública Descargas/ClubDeudas (Android 10+) o AppData
        string? rutaVisible = await GuardarEnDescargasAsync(archivo, mimeLimpio, cancellationToken);

        // 3. Abrir el menú nativo Compartir / Abrir (WhatsApp, visor PDF, Excel, Google Drive, etc.)
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = archivo.NombreArchivo,
                    File = new ShareFile(rutaCache, mimeLimpio)
                });
            });
        }
        catch
        {
            // Si el dispositivo no pudo abrir el diálogo de compartir, el archivo igualmente quedó guardado.
        }

        var mensaje = !string.IsNullOrWhiteSpace(rutaVisible)
            ? $"Guardado en {rutaVisible} (puedes abrirlo desde Archivos > Descargas > ClubDeudas)."
            : $"Archivo listo para compartir: {archivo.NombreArchivo}";

        return new ResultadoDescargaArchivoDto(mensaje, rutaVisible ?? rutaCache);
    }

    private static async Task<string?> GuardarEnDescargasAsync(
        ArchivoExportadoDto archivo,
        string mimeLimpio,
        CancellationToken cancellationToken)
    {
#if ANDROID
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                var resolver = Platform.AppContext.ContentResolver;
                if (resolver is not null)
                {
                    var values = new ContentValues();
                    values.Put(MediaStore.IMediaColumns.DisplayName, archivo.NombreArchivo);
                    values.Put(MediaStore.IMediaColumns.MimeType, mimeLimpio);
                    values.Put(MediaStore.IMediaColumns.RelativePath, "Download/ClubDeudas");

                    var uri = resolver.Insert(MediaStore.Downloads.ExternalContentUri, values);
                    if (uri is not null)
                    {
                        using var stream = resolver.OpenOutputStream(uri);
                        if (stream is not null)
                        {
                            await stream.WriteAsync(archivo.Contenido, cancellationToken);
                            await stream.FlushAsync(cancellationToken);
                            return $"Descargas/ClubDeudas/{archivo.NombreArchivo}";
                        }
                    }
                }
            }
        }
        catch
        {
            // Si MediaStore falla en algún dispositivo, se respalda en el directorio local de la app.
        }
#endif
        var carpetaLocal = Path.Combine(FileSystem.AppDataDirectory, "Exportaciones");
        Directory.CreateDirectory(carpetaLocal);
        var rutaLocal = Path.Combine(carpetaLocal, archivo.NombreArchivo);
        await File.WriteAllBytesAsync(rutaLocal, archivo.Contenido, cancellationToken);
        return rutaLocal;
    }

    private static string ObtenerMimeSinParametros(string contentType)
    {
        var idx = contentType.IndexOf(';');
        return (idx >= 0 ? contentType[..idx] : contentType).Trim();
    }
}
