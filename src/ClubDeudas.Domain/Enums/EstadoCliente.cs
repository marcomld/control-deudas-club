namespace ClubDeudas.Domain.Enums;

/// <summary>
/// Estado de situación de pago de un cliente calculado a partir de sus consumos activos.
/// </summary>
public enum EstadoCliente
{
    AlDia = 0,
    Pendiente = 1,
    EnMora = 2
}
