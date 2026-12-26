namespace ClubDeudas.Application.Common.Interfaces;

/// <summary>
/// Abstracción del reloj del sistema para cálculos deterministas de mora y reportes diarios/mensuales.
/// </summary>
public interface IRelojSistema
{
    DateTime AhoraUtc { get; }
    DateTime HoyLocal { get; }
}
