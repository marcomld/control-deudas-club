using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class ConfiguracionService : IConfiguracionService
{
    private readonly IClubDeudasDbContext _context;

    public ConfiguracionService(IClubDeudasDbContext context)
    {
        _context = context;
    }

    public async Task<ConfiguracionSistemaDto> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var config = await _context.ConfiguracionesSistema
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == 1, cancellationToken);

        if (config is null)
        {
            return new ConfiguracionSistemaDto("Club de Nutrición", 7, "$");
        }

        return new ConfiguracionSistemaDto(config.NombreClub, config.DiasUmbralMora, config.MonedaSimbolo);
    }

    public async Task ActualizarAsync(ConfiguracionSistemaDto request, CancellationToken cancellationToken = default)
    {
        var nombreClub = request.NombreClub?.Trim();
        var simbolo = request.MonedaSimbolo?.Trim();

        if (string.IsNullOrWhiteSpace(nombreClub))
        {
            throw new ReglaNegocioException("El nombre del club es obligatorio.");
        }

        if (nombreClub.Length > 120)
        {
            throw new ReglaNegocioException("El nombre del club no puede superar los 120 caracteres.");
        }

        if (request.DiasUmbralMora < 1 || request.DiasUmbralMora > 365)
        {
            throw new ReglaNegocioException("Los días de umbral de mora deben estar entre 1 y 365.");
        }

        if (string.IsNullOrWhiteSpace(simbolo) || simbolo.Length > 5)
        {
            throw new ReglaNegocioException("El símbolo de moneda es obligatorio y debe tener máximo 5 caracteres.");
        }

        var config = await _context.ConfiguracionesSistema
            .FirstOrDefaultAsync(c => c.Id == 1, cancellationToken);

        if (config is null)
        {
            config = new ConfiguracionSistema
            {
                Id = 1,
                NombreClub = nombreClub,
                DiasUmbralMora = request.DiasUmbralMora,
                MonedaSimbolo = simbolo
            };
            _context.ConfiguracionesSistema.Add(config);
        }
        else
        {
            config.NombreClub = nombreClub;
            config.DiasUmbralMora = request.DiasUmbralMora;
            config.MonedaSimbolo = simbolo;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
