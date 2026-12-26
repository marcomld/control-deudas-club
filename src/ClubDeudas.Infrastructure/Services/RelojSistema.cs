using ClubDeudas.Application.Common.Interfaces;

namespace ClubDeudas.Infrastructure.Services;

/// <summary>
/// Implementación estándar del reloj del sistema.
/// </summary>
public class RelojSistema : IRelojSistema
{
    public DateTime AhoraUtc => DateTime.UtcNow;
    public DateTime HoyLocal => DateTime.Now.Date;
}
