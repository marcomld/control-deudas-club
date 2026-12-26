using ClubDeudas.Application;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Infrastructure;
using ClubDeudas.Maui.Services;
using Microsoft.Extensions.Logging;

namespace ClubDeudas.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "clubdeudas.db");
        builder.Services.AddClubDeudasApplication();
        builder.Services.AddClubDeudasInfrastructure($"Data Source={dbPath}");
        builder.Services.AddScoped<IDescargaArchivoService, MauiDescargaArchivoService>();

        var app = builder.Build();
        ClubDeudas.Infrastructure.DependencyInjection.InicializarBaseDatosAsync(app.Services).GetAwaiter().GetResult();

        return app;
    }
}
