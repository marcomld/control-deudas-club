using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ClubDeudas.Application.Common.Interfaces;

/// <summary>
/// Contrato de persistencia independiente del proveedor de base de datos.
/// </summary>
public interface IClubDeudasDbContext
{
    DbSet<Cliente> Clientes { get; }
    DbSet<Consumo> Consumos { get; }
    DbSet<Abono> Abonos { get; }
    DbSet<AplicacionAbono> AplicacionesAbono { get; }
    DbSet<ConfiguracionSistema> ConfiguracionesSistema { get; }
    DbSet<LogAuditoria> LogsAuditoria { get; }
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
