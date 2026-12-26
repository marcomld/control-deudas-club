using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Consumo (cargo o venta) asociado a un cliente del club.
/// </summary>
public class Consumo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClienteId { get; set; }
    public DateTime FechaConsumo { get; set; } = DateTime.UtcNow;
    public decimal MontoTotal { get; set; }
    public decimal SaldoPendiente { get; set; }
    public EstadoConsumo Estado { get; set; } = EstadoConsumo.Pendiente;
    public string? Nota { get; set; }
    public bool Anulado { get; set; }
    public string? MotivoAnulacion { get; set; }

    public Cliente Cliente { get; set; } = null!;
    public ICollection<AplicacionAbono> Aplicaciones { get; set; } = new List<AplicacionAbono>();

    /// <summary>
    /// Recalcula el estado del consumo en función de su anulación, monto total y saldo pendiente.
    /// </summary>
    public void ActualizarEstado()
    {
        if (Anulado)
        {
            Estado = EstadoConsumo.Anulado;
            return;
        }

        SaldoPendiente = Math.Round(SaldoPendiente, 2, MidpointRounding.AwayFromZero);

        if (SaldoPendiente <= 0m)
        {
            SaldoPendiente = 0m;
            Estado = EstadoConsumo.Pagado;
        }
        else if (SaldoPendiente < MontoTotal)
        {
            Estado = EstadoConsumo.Parcial;
        }
        else
        {
            SaldoPendiente = MontoTotal;
            Estado = EstadoConsumo.Pendiente;
        }
    }
}
