namespace ClubDeudas.Application.DTOs;

public sealed record ArchivoExportadoDto(
    string NombreArchivo,
    string ContentType,
    byte[] Contenido);

public sealed record ResultadoDescargaArchivoDto(
    string MensajeUsuario,
    string? RutaGuardada = null);

public sealed record FiltroAuditoriaRequest(
    string? Entidad = null,
    string? Accion = null,
    DateTime? DesdeUtc = null,
    DateTime? HastaUtc = null,
    int Limite = 100);

public sealed record LogAuditoriaDto(
    Guid Id,
    string Entidad,
    string EntidadId,
    string Accion,
    string DetalleJson,
    DateTime FechaUtc);
