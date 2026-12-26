namespace ClubDeudas.Domain.Entities;

/// <summary>
/// Configuración global singleton (Id = 1) del club de nutrición.
/// </summary>
public class ConfiguracionSistema
{
    public int Id { get; set; } = 1;
    public string NombreClub { get; set; } = "Club de Nutrición";
    public int DiasUmbralMora { get; set; } = 7;
    public string MonedaSimbolo { get; set; } = "$";
}
