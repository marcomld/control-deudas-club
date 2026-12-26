using ClubDeudas.Application.DTOs;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using ClubDeudas.UnitTests.Helpers;
using FluentAssertions;

namespace ClubDeudas.UnitTests.Services;

public class ClienteYDashboardServiceTests
{
    [Fact]
    public async Task EstadosDeClientesYFiltros_DebeClasificarAlDiaPendienteYEnMoraCorrectamente()
    {
        // Fecha actual fija: 2026-12-26; umbral mora por defecto: 7 días
        using var env = new EntornoFinancieroPrueba(new DateTime(2026, 12, 26, 12, 0, 0));

        var idAlDia = await env.ClienteService.CrearAsync(new CrearClienteRequest("Ana Al Día", "0991111111"));
        var idPendiente = await env.ClienteService.CrearAsync(new CrearClienteRequest("Beto Pendiente", "0992222222"));
        var idMora = await env.ClienteService.CrearAsync(new CrearClienteRequest("César Mora", "0993333333"));

        // Ana consume y paga completo
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            idAlDia, new DateTime(2026, 12, 26, 8, 0, 0), 8.00m, MontoAbonoInicial: 8.00m));

        // Beto debe consumo de hace exactamente 7 días (no supera umbral 7 -> Pendiente)
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            idPendiente, new DateTime(2026, 12, 19, 9, 0, 0), 12.00m));

        // César debe consumo de hace 10 días (supera umbral 7 -> EnMora)
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            idMora, new DateTime(2026, 12, 16, 9, 0, 0), 25.50m));

        var todos = await env.ClienteService.ObtenerListaAsync();
        todos.Should().HaveCount(3);
        todos.Single(c => c.Id == idAlDia).Estado.Should().Be(EstadoCliente.AlDia);
        todos.Single(c => c.Id == idPendiente).Estado.Should().Be(EstadoCliente.Pendiente);
        todos.Single(c => c.Id == idMora).Estado.Should().Be(EstadoCliente.EnMora);
        todos.Single(c => c.Id == idMora).DiasAtrasoMaximo.Should().Be(10);

        var enMora = await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(Estado: FiltroEstadoCliente.EnMora));
        enMora.Should().ContainSingle(c => c.Id == idMora);

        var conDeuda = await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(Estado: FiltroEstadoCliente.ConDeuda));
        conDeuda.Select(c => c.Id).Should().BeEquivalentTo(new[] { idPendiente, idMora });

        var porTelefono = await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(Busqueda: "099222"));
        porTelefono.Should().ContainSingle(c => c.Id == idPendiente);

        // Si bajamos el umbral de mora a 5 días, Beto (7 días) también entra en mora
        await env.ConfiguracionService.ActualizarAsync(new ConfiguracionSistemaDto("Club Salud", 5, "$"));
        var enMoraNuevoUmbral = await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(Estado: FiltroEstadoCliente.EnMora));
        enMoraNuevoUmbral.Select(c => c.Id).Should().BeEquivalentTo(new[] { idPendiente, idMora });
    }

    [Fact]
    public async Task Dashboard_DebeCalcularMetricasExactasExcluyendoAnulados()
    {
        using var env = new EntornoFinancieroPrueba(new DateTime(2026, 12, 26, 14, 0, 0));

        var c1 = await env.ClienteService.CrearAsync(new CrearClienteRequest("Cliente 1"));
        var c2 = await env.ClienteService.CrearAsync(new CrearClienteRequest("Cliente 2"));

        // Consumo en mora hace 12 días ($30.00)
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            c1, new DateTime(2026, 12, 14, 10, 0, 0), 30.00m));

        // Abono en noviembre (no debe sumar en CobradoMes de diciembre)
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            c2, new DateTime(2026, 11, 20, 10, 0, 0), 20.00m, MontoAbonoInicial: 20.00m));

        // Abono este mes hace 5 días ($10.00) -> saldo c1 queda en $20.00
        await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            c1, new DateTime(2026, 12, 21, 11, 0, 0), 10.00m));

        // Abono hoy ($5.50) -> saldo c1 queda en $14.50
        await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            c1, new DateTime(2026, 12, 26, 9, 0, 0), 5.50m));

        // Abono hoy luego anulado ($4.00) -> NO debe contar en CobradoHoy ni CobradoMes
        var abonoAnulado = await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            c1, new DateTime(2026, 12, 26, 10, 0, 0), 4.00m));
        await env.AbonoService.AnularAsync(new AnularMovimientoRequest(abonoAnulado.AbonoId, "Duplicado"));

        // Consumo hoy ($8.25) para c2
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            c2, new DateTime(2026, 12, 26, 10, 30, 0), 8.25m));

        var resumen = await env.DashboardService.ObtenerResumenAsync();

        resumen.TotalPorCobrar.Should().Be(22.75m); // 14.50 + 8.25
        resumen.CobradoHoy.Should().Be(5.50m);
        resumen.CobradoMes.Should().Be(15.50m); // 10.00 + 5.50
        resumen.TotalClientesActivos.Should().Be(2);
        resumen.ClientesConDeuda.Should().Be(2);
        resumen.ClientesEnMora.Should().Be(1);
        resumen.AlertasEnMora.Should().ContainSingle(a => a.ClienteId == c1 && a.SaldoPendiente == 14.50m && a.DiasAtraso == 12);
    }

    [Fact]
    public async Task DesactivarCliente_DebeBloquearSiTieneSaldoYPemitirCuandoEstaAlDia()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Marta Ríos"));
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 25), 5.00m));

        var desactivarConDeuda = () => env.ClienteService.DesactivarAsync(clienteId);
        await desactivarConDeuda.Should().ThrowAsync<ReglaNegocioException>();

        await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 26), 5.00m));

        await env.ClienteService.DesactivarAsync(clienteId);

        var activos = await env.ClienteService.ObtenerListaAsync();
        activos.Should().BeEmpty();

        var conInactivos = await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(IncluirInactivos: true));
        conInactivos.Should().ContainSingle(c => c.Id == clienteId && !c.Activo);

        await env.ClienteService.ReactivarAsync(clienteId);
        var reactivados = await env.ClienteService.ObtenerListaAsync();
        reactivados.Should().ContainSingle(c => c.Id == clienteId && c.Activo);
    }

    [Fact]
    public async Task EliminarDefinitivamente_SinMovimientos_DebeEliminarYRegistrarAuditoria()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Cliente Prueba Vacío"));

        var detalle = await env.ClienteService.ObtenerDetalleAsync(clienteId);
        detalle.TieneMovimientos.Should().BeFalse();

        await env.ClienteService.EliminarDefinitivamenteAsync(clienteId);

        (await env.ClienteService.ObtenerListaAsync(new FiltroClientesRequest(IncluirInactivos: true))).Should().BeEmpty();

        var logEliminacion = env.Context.LogsAuditoria
            .FirstOrDefault(l => l.Entidad == "Cliente" && l.EntidadId == clienteId.ToString() && l.Accion == "Eliminar");
        logEliminacion.Should().NotBeNull();
        logEliminacion!.DetalleJson.Should().Contain("Cliente Prueba Vacío");
    }

    [Fact]
    public async Task EliminarDefinitivamente_ConHistorialFinancieroPagadoOAnulado_DebeBloquearPorInmutabilidad()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Cliente Con Historial"));

        var consumo = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 26), 6.00m));
        await env.ConsumoService.AnularAsync(new AnularMovimientoRequest(consumo.ConsumoId, "Consumo de prueba"));

        var detalle = await env.ClienteService.ObtenerDetalleAsync(clienteId);
        detalle.SaldoPendiente.Should().Be(0m);
        detalle.TieneMovimientos.Should().BeTrue();

        // Eliminación física bloqueada por inmutabilidad contable
        var intentoEliminar = () => env.ClienteService.EliminarDefinitivamenteAsync(clienteId);
        await intentoEliminar.Should().ThrowAsync<ReglaNegocioException>()
            .WithMessage("*inmutabilidad contable*");

        // Archivar (desactivar) sí debe permitirse porque el saldo es $0.00
        await env.ClienteService.DesactivarAsync(clienteId);
        (await env.ClienteService.ObtenerListaAsync()).Should().BeEmpty();
    }
}
