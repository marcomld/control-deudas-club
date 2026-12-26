namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Registro inmutable de auditoría para trazabilidad de altas, modificaciones y anulaciones.
/// </summary>
public class LogAuditoria
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Entidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string DetalleJson { get; set; } = "{}";
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}
