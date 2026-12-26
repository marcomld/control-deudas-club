using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Infrastructure.Persistence;
using ClubDeudas.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClubDeudas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddClubDeudasInfrastructure(
        this IServiceCollection services,
        string sqliteConnectionString)
    {
        services.AddSingleton(new SqliteStorageOptions(sqliteConnectionString));
        services.AddSingleton<IRelojSistema, RelojSistema>();

        services.AddDbContext<ClubDeudasDbContext>(options =>
            options.UseSqlite(sqliteConnectionString));

        services.AddScoped<IClubDeudasDbContext>(sp =>
            sp.GetRequiredService<ClubDeudasDbContext>());

        services.AddScoped<IExportacionService, ExportacionService>();
        services.AddScoped<IRespaldoService, SqliteRespaldoService>();

        return services;
    }

    /// <summary>
    /// Aplica las migraciones pendientes al arrancar el host (Web o MAUI).
    /// </summary>
    public static async Task InicializarBaseDatosAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ClubDeudasDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
