using System.Text;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Services;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Infrastructure.Persistence;
using ClubDeudas.Infrastructure.Services;
using ClubDeudas.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Integration;

/// <summary>
/// Pruebas integrales de aceptación extremo a extremo simulando un mes operativo completo
/// en un club de nutrición con base de datos SQLite real en archivo.
/// </summary>
public class FlujoAceptacionClubTests
{
    [Fact]
    public async Task FlujoCompletoClubDeNutricion_DebeMantenerSaldosExactosAuditoriaExportacionYRespaldo()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"clubdeudas_e2e_{Guid.NewGuid():N}.db");
        var connString = $"Data Source={dbPath}";
        var reloj = new RelojFalso(new DateTime(2026, 12, 26, 11, 0, 0));

        try
        {
            var options = new DbContextOptionsBuilder<ClubDeudasDbContext>()
                .UseSqlite(connString)
                .Options;

            await using var context = new ClubDeudasDbContext(options, reloj);
            await context.Database.MigrateAsync();

            var configService = new ConfiguracionService(context);
            var clienteService = new ClienteService(context, reloj, configService);
            var consumoService = new ConsumoService(context, reloj);
            var abonoService = new AbonoService(context, reloj);
            var dashboardService = new DashboardService(context, reloj, configService);
            var auditoriaService = new AuditoriaService(context);
            var exportacionService = new ExportacionService(context, clienteService, configService, reloj);
            var respaldoService = new SqliteRespaldoService(new SqliteStorageOptions(connString), reloj);

            // 1. Configurar club
            await configService.ActualizarAsync(new ConfiguracionSistemaDto("Club Nutrición Energía", 7, "$"));

            // 2. Registrar clientes
            var idMaria = await clienteService.CrearAsync(new CrearClienteRequest("María Sánchez", "0991002003", "Viene en las mañanas"));
            var idCarlos = await clienteService.CrearAsync(new CrearClienteRequest("Carlos Paredes", "0994005006"));
            var idLucia = await clienteService.CrearAsync(new CrearClienteRequest("Lucía Romero"));

            // 3. María acumula dos consumos anteriores (10 dic $10.00 y 15 dic $8.50)
            var mDeuda1 = await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idMaria, new DateTime(2026, 12, 10, 8, 30, 0), 10.00m, Nota: "Batido + té"));
            var mDeuda2 = await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idMaria, new DateTime(2026, 12, 15, 8, 45, 0), 8.50m, Nota: "Waffle proteico"));

            // 4. Hoy 26 dic, María consume $6.00 y paga lo de hoy completo (no debe tocar deudas anteriores)
            await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idMaria, new DateTime(2026, 12, 26, 8, 0, 0), 6.00m, MontoAbonoInicial: 6.00m,
                MetodoPagoInicial: MetodoPago.Efectivo, Nota: "Batido del día"));

            // 5. María entrega un abono FIFO de $12.00 -> liquida deuda 1 ($10.00) y reduce deuda 2 en $2.00 (queda $6.50)
            var mAbonoFifo = await abonoService.RegistrarAsync(new RegistrarAbonoRequest(
                idMaria, new DateTime(2026, 12, 26, 8, 10, 0), 12.00m,
                MetodoPago.Transferencia, ModoAplicacionAbono.FIFO, Nota: "Abono semanal"));

            mAbonoFifo.SaldoPendienteClienteRestante.Should().Be(6.50m);

            // 6. Carlos tiene una deuda antigua en mora (12 dic, $20.00) y un consumo de hoy ($7.00)
            var cDeudaAntigua = await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idCarlos, new DateTime(2026, 12, 12, 9, 0, 0), 20.00m, Nota: "Paquete semanal"));
            var cConsumoHoy = await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idCarlos, new DateTime(2026, 12, 26, 9, 0, 0), 7.00m, Nota: "Té + fibra"));

            // Carlos paga manualmente: $7.00 a hoy + $5.00 a la deuda antigua ($12.00 total)
            await abonoService.RegistrarAsync(new RegistrarAbonoRequest(
                idCarlos, new DateTime(2026, 12, 26, 9, 5, 0), 12.00m,
                MetodoPago.Efectivo, ModoAplicacionAbono.Manual,
                Nota: "Cubre hoy y abona $5 a deuda pasada",
                AplicacionesManuales: new[]
                {
                    new AplicacionManualItem(cConsumoHoy.ConsumoId, 7.00m),
                    new AplicacionManualItem(cDeudaAntigua.ConsumoId, 5.00m)
                }));

            // 7. Lucía consume hoy $9.00 y paga completo; luego se registra un consumo erróneo y se anula
            await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idLucia, new DateTime(2026, 12, 26, 9, 30, 0), 9.00m, MontoAbonoInicial: 9.00m));
            var lError = await consumoService.RegistrarAsync(new RegistrarConsumoRequest(
                idLucia, new DateTime(2026, 12, 26, 9, 35, 0), 9.00m, Nota: "Duplicado por error"));
            await consumoService.AnularAsync(new AnularMovimientoRequest(lError.ConsumoId, "Consumo duplicado"));

            // 8. Verificar Dashboard global:
            // Total por cobrar: María ($6.50) + Carlos ($15.00) + Lucía ($0.00) = $21.50
            // Cobrado hoy: María ($6.00 + $12.00) + Carlos ($12.00) + Lucía ($9.00) = $39.00
            // En mora (>7 días): María (deuda2 del 15 dic = 11 días) y Carlos (deuda antigua del 12 dic = 14 días)
            var dashboard = await dashboardService.ObtenerResumenAsync();
            dashboard.NombreClub.Should().Be("Club Nutrición Energía");
            dashboard.TotalPorCobrar.Should().Be(21.50m);
            dashboard.CobradoHoy.Should().Be(39.00m);
            dashboard.CobradoMes.Should().Be(39.00m);
            dashboard.TotalClientesActivos.Should().Be(3);
            dashboard.ClientesConDeuda.Should().Be(2);
            dashboard.ClientesEnMora.Should().Be(2);
            dashboard.AlertasEnMora.Select(a => a.ClienteId).Should().ContainInOrder(idCarlos, idMaria);

            // 9. Verificar detalle e historial de María
            var detalleMaria = await clienteService.ObtenerDetalleAsync(idMaria);
            detalleMaria.SaldoPendiente.Should().Be(6.50m);
            detalleMaria.Estado.Should().Be(EstadoCliente.EnMora);
            detalleMaria.DeudasActivas.Should().ContainSingle(d => d.Id == mDeuda2.ConsumoId && d.SaldoPendiente == 6.50m);
            detalleMaria.HistorialMovimientos.Should().HaveCount(5); // 3 consumos + 2 abonos

            // 10. Verificar exportación PDF y CSV
            var pdfMaria = await exportacionService.ExportarEstadoCuentaPdfAsync(idMaria);
            Encoding.Latin1.GetString(pdfMaria.Contenido).Should().StartWith("%PDF-1.4").And.Contain("6.50");

            var csvGlobal = await exportacionService.ExportarMovimientosCsvAsync();
            var csvTexto = Encoding.UTF8.GetString(csvGlobal.Contenido, 3, csvGlobal.Contenido.Length - 3);
            csvTexto.Should().Contain("María Sánchez").And.Contain("Carlos Paredes").And.Contain("Consumo duplicado");

            // 11. Verificar auditoría completa (incluyendo anulación)
            var logs = await auditoriaService.ConsultarAsync(new FiltroAuditoriaRequest(Limite: 200));
            logs.Should().Contain(l => l.Entidad == "Consumo" && l.Accion == "Anular" && l.EntidadId == lError.ConsumoId.ToString());
            logs.Should().Contain(l => l.Entidad == "Abono" && l.Accion == "Crear" && l.EntidadId == mAbonoFifo.AbonoId.ToString());

            // 12. Verificar respaldo SQLite íntegro
            var respaldo = await respaldoService.ExportarBaseDatosAsync();
            respaldo.Contenido.Length.Should().BeGreaterThan(4096);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "", "-wal", "-shm", ".bak" })
            {
                var p = dbPath + suffix;
                if (File.Exists(p)) File.Delete(p);
            }
        }
    }
}
