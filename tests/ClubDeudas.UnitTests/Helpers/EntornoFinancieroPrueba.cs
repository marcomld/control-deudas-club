using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.Services;
using ClubDeudas.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Helpers;

public sealed class RelojFalso : IRelojSistema
{
    public DateTime AhoraUtc { get; set; }
    public DateTime HoyLocal { get; set; }

    public RelojFalso(DateTime fechaLocal)
    {
        HoyLocal = fechaLocal.Date;
        AhoraUtc = DateTime.SpecifyKind(fechaLocal, DateTimeKind.Utc);
    }
}

public sealed class EntornoFinancieroPrueba : IDisposable
{
    private readonly SqliteConnection _connection;

    public ClubDeudasDbContext Context { get; }
    public RelojFalso Reloj { get; }
    public ConfiguracionService ConfiguracionService { get; }
    public ClienteService ClienteService { get; }
    public ConsumoService ConsumoService { get; }
    public AbonoService AbonoService { get; }
    public DashboardService DashboardService { get; }

    public EntornoFinancieroPrueba(DateTime? fechaReferencia = null)
    {
        Reloj = new RelojFalso(fechaReferencia ?? new DateTime(2026, 12, 26, 10, 0, 0));

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ClubDeudasDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ClubDeudasDbContext(options, Reloj);
        Context.Database.Migrate();

        ConfiguracionService = new ConfiguracionService(Context);
        ClienteService = new ClienteService(Context, Reloj, ConfiguracionService);
        ConsumoService = new ConsumoService(Context, Reloj);
        AbonoService = new AbonoService(Context, Reloj);
        DashboardService = new DashboardService(Context, Reloj, ConfiguracionService);
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
