namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Tabla puente de trazabilidad exacta entre un Abono y los Consumos a los que se aplicó.
/// </summary>
public class AplicacionAbono
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AbonoId { get; set; }
    public Guid ConsumoId { get; set; }
    public decimal MontoAplicado { get; set; }
    public DateTime FechaAplicacion { get; set; } = DateTime.UtcNow;

    public Abono Abono { get; set; } = null!;
    public Consumo Consumo { get; set; } = null!;
}
