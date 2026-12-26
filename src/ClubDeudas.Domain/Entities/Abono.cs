using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Abono (ingreso de dinero) realizado por un cliente para amortizar uno o más consumos.
/// </summary>
public class Abono
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClienteId { get; set; }
    public DateTime FechaAbono { get; set; } = DateTime.UtcNow;
    public decimal MontoTotal { get; set; }
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;
    public ModoAplicacionAbono ModoAplicacion { get; set; } = ModoAplicacionAbono.FIFO;
    public string? Nota { get; set; }
    public bool Anulado { get; set; }
    public string? MotivoAnulacion { get; set; }

    public Cliente Cliente { get; set; } = null!;
    public ICollection<AplicacionAbono> Aplicaciones { get; set; } = new List<AplicacionAbono>();
}
