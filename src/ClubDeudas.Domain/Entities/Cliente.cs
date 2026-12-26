namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Cliente del club de nutrición. Su saldo se calcula siempre a partir de sus consumos activos.
/// </summary>
public class Cliente
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Notas { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public ICollection<Consumo> Consumos { get; set; } = new List<Consumo>();
    public ICollection<Abono> Abonos { get; set; } = new List<Abono>();
}
