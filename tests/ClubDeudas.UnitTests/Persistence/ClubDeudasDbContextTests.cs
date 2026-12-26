using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Persistence;

public class ClubDeudasDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ClubDeudasDbContext _context;

    public ClubDeudasDbContextTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ClubDeudasDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ClubDeudasDbContext(options);
        _context.Database.Migrate();
    }

    [Fact]
    public async Task MigracionInicial_DebeCrearConfiguracionSistemaPorDefecto()
    {
        var config = await _context.ConfiguracionesSistema.SingleAsync();

        config.Id.Should().Be(1);
        config.NombreClub.Should().Be("Club de Nutrición");
        config.DiasUmbralMora.Should().Be(7);
        config.MonedaSimbolo.Should().Be("$");
    }

    [Fact]
    public async Task GuardarEntidadesFinancieras_DebePreservarPrecisionDecimalYRegistrarAuditoriaCrear()
    {
        var cliente = new Cliente
        {
            NombreCompleto = "Ana López",
            Telefono = "0991234567",
            Notas = "Cliente frecuente"
        };

        var consumo = new Consumo
        {
            Cliente = cliente,
            FechaConsumo = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc),
            MontoTotal = 12.75m,
            SaldoPendiente = 7.50m,
            Estado = EstadoConsumo.Parcial,
            Nota = "Batido + té"
        };

        var abono = new Abono
        {
            Cliente = cliente,
            FechaAbono = new DateTime(2026, 12, 20, 10, 5, 0, DateTimeKind.Utc),
            MontoTotal = 5.25m,
            MetodoPago = MetodoPago.Efectivo,
            ModoAplicacion = ModoAplicacionAbono.Manual,
            Nota = "Abono inicial"
        };

        var aplicacion = new AplicacionAbono
        {
            Abono = abono,
            Consumo = consumo,
            MontoAplicado = 5.25m,
            FechaAplicacion = new DateTime(2026, 12, 20, 10, 5, 0, DateTimeKind.Utc)
        };

        _context.Clientes.Add(cliente);
        _context.Consumos.Add(consumo);
        _context.Abonos.Add(abono);
        _context.AplicacionesAbono.Add(aplicacion);
        await _context.SaveChangesAsync();

        var consumoGuardado = await _context.Consumos
            .Include(c => c.Aplicaciones)
            .SingleAsync(c => c.Id == consumo.Id);

        consumoGuardado.MontoTotal.Should().Be(12.75m);
        consumoGuardado.SaldoPendiente.Should().Be(7.50m);
        consumoGuardado.Aplicaciones.Should().HaveCount(1);
        consumoGuardado.Aplicaciones.First().MontoAplicado.Should().Be(5.25m);

        var logs = await _context.LogsAuditoria.ToListAsync();
        logs.Should().Contain(l => l.Entidad == nameof(Cliente) && l.Accion == "Crear" && l.EntidadId == cliente.Id.ToString());
        logs.Should().Contain(l => l.Entidad == nameof(Consumo) && l.Accion == "Crear" && l.EntidadId == consumo.Id.ToString());
        logs.Should().Contain(l => l.Entidad == nameof(Abono) && l.Accion == "Crear" && l.EntidadId == abono.Id.ToString());
        logs.Should().Contain(l => l.Entidad == nameof(AplicacionAbono) && l.Accion == "Crear" && l.EntidadId == aplicacion.Id.ToString());
    }

    [Fact]
    public async Task ActualizarYAnularConsumo_DebeRegistrarAccionesActualizarYAnularEnAuditoria()
    {
        var cliente = new Cliente { NombreCompleto = "Carlos Ruiz" };
        var consumo = new Consumo
        {
            Cliente = cliente,
            MontoTotal = 15.00m,
            SaldoPendiente = 15.00m,
            Estado = EstadoConsumo.Pendiente
        };

        _context.Clientes.Add(cliente);
        _context.Consumos.Add(consumo);
        await _context.SaveChangesAsync();

        consumo.Nota = "Nota actualizada";
        await _context.SaveChangesAsync();

        consumo.Anulado = true;
        consumo.MotivoAnulacion = "Error de registro";
        consumo.ActualizarEstado();
        await _context.SaveChangesAsync();

        var logsConsumo = await _context.LogsAuditoria
            .Where(l => l.Entidad == nameof(Consumo) && l.EntidadId == consumo.Id.ToString())
            .OrderBy(l => l.FechaUtc)
            .ToListAsync();

        logsConsumo.Select(l => l.Accion).Should().ContainInOrder("Crear", "Actualizar", "Anular");
        logsConsumo.Last().DetalleJson.Should().Contain("Error de registro");
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
