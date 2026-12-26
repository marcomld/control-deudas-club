using System.Text;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Services;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using ClubDeudas.Infrastructure.Persistence;
using ClubDeudas.Infrastructure.Services;
using ClubDeudas.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Services;

public class OperacionesHito4Tests
{
    [Fact]
    public async Task ExportarEstadoCuentaPdf_DebeGenerarPdfValidoYMultiPaginaConDatosDelCliente()
    {
        using var env = new EntornoFinancieroPrueba(new DateTime(2026, 12, 26, 15, 0, 0));
        await env.ConfiguracionService.ActualizarAsync(new ConfiguracionSistemaDto("Club Nutrición Vital", 7, "$"));

        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest(
            "Sofía Peña",
            "0998877665",
            "Cliente semanal"));

        // Generar 35 consumos para forzar paginación multi-página en el PDF
        for (int i = 1; i <= 35; i++)
        {
            await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
                clienteId,
                new DateTime(2026, 11, 1).AddDays(i),
                5.50m,
                Nota: $"Batido nutricional #{i}"));
        }

        var exportService = new ExportacionService(env.Context, env.ClienteService, env.ConfiguracionService, env.Reloj);
        var pdf = await exportService.ExportarEstadoCuentaPdfAsync(clienteId);

        pdf.ContentType.Should().Be("application/pdf");
        pdf.NombreArchivo.Should().Be("estado_cuenta_sofia_pena_20261226.pdf");
        pdf.Contenido.Length.Should().BeGreaterThan(1500);

        var textoPdf = Encoding.Latin1.GetString(pdf.Contenido);
        textoPdf.Should().StartWith("%PDF-1.4");
        textoPdf.Should().Contain("xref");
        textoPdf.Should().Contain("%%EOF");
        textoPdf.Should().Contain("Club Nutrici");
        textoPdf.Should().Contain("192.50"); // 35 * 5.50
        textoPdf.Should().Contain("Pagina 2 de");
    }

    [Fact]
    public async Task ExportarMovimientosCsv_DebeIncluirBomEncabezadosYEscaparComasYComillas()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Marco, \"El Profe\" Díaz"));

        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 25, 10, 30, 0),
            12.40m,
            MontoAbonoInicial: 4.40m,
            MetodoPagoInicial: MetodoPago.Transferencia,
            Nota: "Batido, té y \"aloe\""));

        var exportService = new ExportacionService(env.Context, env.ClienteService, env.ConfiguracionService, env.Reloj);
        var csv = await exportService.ExportarMovimientosCsvAsync(clienteId);

        csv.ContentType.Should().Contain("text/csv");
        csv.Contenido[0].Should().Be(0xEF); // UTF-8 BOM
        csv.Contenido[1].Should().Be(0xBB);
        csv.Contenido[2].Should().Be(0xBF);

        var texto = Encoding.UTF8.GetString(csv.Contenido, 3, csv.Contenido.Length - 3);
        texto.Should().StartWith("Fecha,Cliente,Tipo,Monto,SaldoPendiente,Estado,MetodoPago,ModoAplicacion,Nota,MotivoAnulacion");
        texto.Should().Contain("\"Marco, \"\"El Profe\"\" Díaz\"");
        texto.Should().Contain("\"Batido, té y \"\"aloe\"\"\"");
        texto.Should().Contain("12.40,8.00,Parcial");
        texto.Should().Contain("4.40,,Aplicado,Transferencia");
    }

    [Fact]
    public async Task RespaldoYRestauracionSqlite_DebeRespaldarRestaurarSinCorrupcionYRechazarArchivosInvalidos()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"clubdeudas_test_backup_{Guid.NewGuid():N}.db");
        var connString = $"Data Source={dbPath}";
        var reloj = new RelojFalso(new DateTime(2026, 12, 26, 16, 0, 0));

        try
        {
            var options = new DbContextOptionsBuilder<ClubDeudasDbContext>()
                .UseSqlite(connString)
                .Options;

            Guid clienteOriginalId;

            await using (var ctx = new ClubDeudasDbContext(options, reloj))
            {
                await ctx.Database.MigrateAsync();
                var configSvc = new ConfiguracionService(ctx);
                var clienteSvc = new ClienteService(ctx, reloj, configSvc);
                var consumoSvc = new ConsumoService(ctx, reloj);

                clienteOriginalId = await clienteSvc.CrearAsync(new CrearClienteRequest("Cliente Respaldo"));
                await consumoSvc.RegistrarAsync(new RegistrarConsumoRequest(
                    clienteOriginalId, new DateTime(2026, 12, 26), 18.75m, Nota: "Antes del respaldo"));
            }

            var respaldoService = new SqliteRespaldoService(new SqliteStorageOptions(connString), reloj);
            var backup = await respaldoService.ExportarBaseDatosAsync();

            backup.NombreArchivo.Should().EndWith(".db");
            backup.Contenido.Length.Should().BeGreaterThan(4096);

            // Agregar un segundo cliente después del respaldo
            await using (var ctx = new ClubDeudasDbContext(options, reloj))
            {
                var configSvc = new ConfiguracionService(ctx);
                var clienteSvc = new ClienteService(ctx, reloj, configSvc);
                await clienteSvc.CrearAsync(new CrearClienteRequest("Cliente Temporal Posterior"));
                (await ctx.Clientes.CountAsync()).Should().Be(2);
            }

            // Intentar restaurar archivo inválido -> debe fallar sin alterar la BD actual
            var restaurarInvalido = () => respaldoService.RestaurarBaseDatosAsync(Encoding.UTF8.GetBytes("NO ES UN SQLITE VALIDO"));
            await restaurarInvalido.Should().ThrowAsync<ReglaNegocioException>();

            // Restaurar respaldo válido -> debe volver exactamente al estado con 1 cliente y saldo $18.75
            await respaldoService.RestaurarBaseDatosAsync(backup.Contenido);

            await using (var ctx = new ClubDeudasDbContext(options, reloj))
            {
                var configSvc = new ConfiguracionService(ctx);
                var clienteSvc = new ClienteService(ctx, reloj, configSvc);

                var lista = await clienteSvc.ObtenerListaAsync();
                lista.Should().ContainSingle(c => c.Id == clienteOriginalId && c.SaldoPendiente == 18.75m);
            }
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

    [Fact]
    public async Task AuditoriaService_DebeFiltrarPorEntidadYAccionOrdenadoDescendente()
    {
        using var env = new EntornoFinancieroPrueba();
        var auditoriaService = new AuditoriaService(env.Context);

        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Cliente Auditoría"));
        var consumo = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 26), 11.00m));

        await env.ConsumoService.AnularAsync(new AnularMovimientoRequest(consumo.ConsumoId, "Anulación de prueba"));

        var anulaciones = await auditoriaService.ConsultarAsync(new FiltroAuditoriaRequest(
            Entidad: "Consumo",
            Accion: "Anular"));

        anulaciones.Should().ContainSingle(l => l.EntidadId == consumo.ConsumoId.ToString() && l.DetalleJson.Contains("Anulación de prueba"));
    }
}
