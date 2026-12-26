using ClubDeudas.Application;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Infrastructure;
using ClubDeudas.Web.Components;
using ClubDeudas.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var dbPath = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "clubdeudas.db")}";

builder.Services.AddClubDeudasApplication();
builder.Services.AddClubDeudasInfrastructure(dbPath);
builder.Services.AddScoped<IDescargaArchivoService, WebDescargaArchivoService>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

await ClubDeudas.Infrastructure.DependencyInjection.InicializarBaseDatosAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(ClubDeudas.UI.Layout.MainLayout).Assembly);

app.Run();
