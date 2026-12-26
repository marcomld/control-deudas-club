using ClubDeudas.Application.Interfaces;
using ClubDeudas.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ClubDeudas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddClubDeudasApplication(this IServiceCollection services)
    {
        services.AddScoped<IConfiguracionService, ConfiguracionService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<IConsumoService, ConsumoService>();
        services.AddScoped<IAbonoService, AbonoService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        return services;
    }
}
