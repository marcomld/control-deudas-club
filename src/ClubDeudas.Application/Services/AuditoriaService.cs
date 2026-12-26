using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class AuditoriaService : IAuditoriaService
{
    private readonly IClubDeudasDbContext _context;

    public AuditoriaService(IClubDeudasDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LogAuditoriaDto>> ConsultarAsync(
        FiltroAuditoriaRequest? filtro = null,
        CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroAuditoriaRequest();
        var limite = Math.Clamp(filtro.Limite, 1, 500);

        var query = _context.LogsAuditoria.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            var entidad = filtro.Entidad.Trim();
            query = query.Where(l => l.Entidad == entidad);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Accion))
        {
            var accion = filtro.Accion.Trim();
            query = query.Where(l => l.Accion == accion);
        }

        if (filtro.DesdeUtc.HasValue)
        {
            query = query.Where(l => l.FechaUtc >= filtro.DesdeUtc.Value);
        }

        if (filtro.HastaUtc.HasValue)
        {
            query = query.Where(l => l.FechaUtc <= filtro.HastaUtc.Value);
        }

        return await query
            .OrderByDescending(l => l.FechaUtc)
            .Take(limite)
            .Select(l => new LogAuditoriaDto(
                l.Id,
                l.Entidad,
                l.EntidadId,
                l.Accion,
                l.DetalleJson,
                l.FechaUtc))
            .ToListAsync(cancellationToken);
    }
}
