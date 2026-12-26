using ClubDeudas.Application.DTOs;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using ClubDeudas.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Services;

public class AbonoServiceTests
{
    [Fact]
    public async Task AbonoFifoPequeno_DebeCubrirParcialmenteDeudaMasAntiguaSinTocarSegundaDeuda()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Pedro Vega"));

        var deuda1 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 10), 10.00m, Nota: "Deuda 1"));
        var deuda2 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 15), 8.00m, Nota: "Deuda 2"));

        var abono = await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 20), 4.00m, MetodoPago.Efectivo, ModoAplicacionAbono.FIFO));

        abono.SaldoPendienteClienteRestante.Should().Be(14.00m);
        abono.Aplicaciones.Should().HaveCount(1);
        abono.Aplicaciones[0].ConsumoId.Should().Be(deuda1.ConsumoId);
        abono.Aplicaciones[0].MontoAAplicar.Should().Be(4.00m);
        abono.Aplicaciones[0].SaldoResultante.Should().Be(6.00m);

        var c1 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda1.ConsumoId);
        var c2 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda2.ConsumoId);

        c1.SaldoPendiente.Should().Be(6.00m);
        c1.Estado.Should().Be(EstadoConsumo.Parcial);
        c2.SaldoPendiente.Should().Be(8.00m);
        c2.Estado.Should().Be(EstadoConsumo.Pendiente);
    }

    [Fact]
    public async Task AbonoFifoGrande_DebeLiquidarDeuda1YReducirDeuda2Exactamente()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Carla Méndez"));

        var deuda1 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 10), 10.25m, Nota: "Deuda 1"));
        var deuda2 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 15), 12.50m, Nota: "Deuda 2"));
        var deuda3 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 20), 5.00m, Nota: "Deuda 3"));

        var vistaPrevia = await env.AbonoService.CalcularVistaPreviaFifoAsync(clienteId, 15.00m);
        vistaPrevia.Should().HaveCount(2);
        vistaPrevia[0].MontoAAplicar.Should().Be(10.25m);
        vistaPrevia[0].SaldoResultante.Should().Be(0m);
        vistaPrevia[1].MontoAAplicar.Should().Be(4.75m);
        vistaPrevia[1].SaldoResultante.Should().Be(7.75m);

        var resultado = await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 26), 15.00m, MetodoPago.Transferencia, ModoAplicacionAbono.FIFO));

        resultado.SaldoPendienteClienteRestante.Should().Be(12.75m);
        resultado.Aplicaciones.Should().BeEquivalentTo(vistaPrevia);

        var c1 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda1.ConsumoId);
        var c2 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda2.ConsumoId);
        var c3 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda3.ConsumoId);

        c1.Estado.Should().Be(EstadoConsumo.Pagado);
        c1.SaldoPendiente.Should().Be(0m);
        c2.Estado.Should().Be(EstadoConsumo.Parcial);
        c2.SaldoPendiente.Should().Be(7.75m);
        c3.Estado.Should().Be(EstadoConsumo.Pendiente);
        c3.SaldoPendiente.Should().Be(5.00m);
    }

    [Fact]
    public async Task AbonoManual_DebeAplicarExactamenteALosConsumosElegidos()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Diego Paredes"));

        var deudaAntigua = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 12), 20.00m, Nota: "Semana pasada"));
        var consumoHoy = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 26), 7.50m, Nota: "Consumo de hoy"));

        // Paga completo lo de hoy ($7.50) y abona $5.00 a la deuda de la semana pasada
        var resultado = await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId,
            new DateTime(2026, 12, 26),
            12.50m,
            MetodoPago.Efectivo,
            ModoAplicacionAbono.Manual,
            Nota: "Paga hoy + abono a deuda anterior",
            AplicacionesManuales: new[]
            {
                new AplicacionManualItem(consumoHoy.ConsumoId, 7.50m),
                new AplicacionManualItem(deudaAntigua.ConsumoId, 5.00m)
            }));

        resultado.SaldoPendienteClienteRestante.Should().Be(15.00m);

        var cHoy = await env.Context.Consumos.SingleAsync(c => c.Id == consumoHoy.ConsumoId);
        var cAntigua = await env.Context.Consumos.SingleAsync(c => c.Id == deudaAntigua.ConsumoId);

        cHoy.Estado.Should().Be(EstadoConsumo.Pagado);
        cHoy.SaldoPendiente.Should().Be(0m);
        cAntigua.Estado.Should().Be(EstadoConsumo.Parcial);
        cAntigua.SaldoPendiente.Should().Be(15.00m);
    }

    [Fact]
    public async Task AbonoSuperiorALaDeudaOCero_DebeSerBloqueado()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Laura Ortiz"));
        await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 20), 10.00m));

        var abonoCero = () => env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 26), 0m));
        await abonoCero.Should().ThrowAsync<ReglaNegocioException>();

        var abonoNegativo = () => env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 26), -3.00m));
        await abonoNegativo.Should().ThrowAsync<ReglaNegocioException>();

        var sobrepago = () => env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 26), 10.01m));
        await sobrepago.Should().ThrowAsync<ReglaNegocioException>()
            .WithMessage("*supera la deuda pendiente*");
    }

    [Fact]
    public async Task AbonoManualInconsistente_DebeSerRechazado()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Andrés León"));
        var deuda = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 20), 10.00m));

        var sumaIncorrecta = () => env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId,
            new DateTime(2026, 12, 26),
            8.00m,
            ModoAplicacion: ModoAplicacionAbono.Manual,
            AplicacionesManuales: new[] { new AplicacionManualItem(deuda.ConsumoId, 5.00m) }));

        await sumaIncorrecta.Should().ThrowAsync<ReglaNegocioException>()
            .WithMessage("*coincidir exactamente*");
    }

    [Fact]
    public async Task AnularAbonoFifo_DebeRevertirSaldosYEstadosDeTodosLosConsumosAfectados()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Valeria Cruz"));

        var deuda1 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 10), 10.00m));
        var deuda2 = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId, new DateTime(2026, 12, 12), 10.00m));

        // Primer abono válido de $4.00 -> deuda1 queda en $6.00
        await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 15), 4.00m));

        // Segundo abono de $10.00 -> liquida deuda1 ($6.00) y abona $4.00 a deuda2 (queda $6.00)
        var abonoErroneo = await env.AbonoService.RegistrarAsync(new RegistrarAbonoRequest(
            clienteId, new DateTime(2026, 12, 20), 10.00m));

        // Anular segundo abono
        await env.AbonoService.AnularAsync(new AnularMovimientoRequest(abonoErroneo.AbonoId, "Transferencia rechazada"));

        var c1 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda1.ConsumoId);
        var c2 = await env.Context.Consumos.SingleAsync(c => c.Id == deuda2.ConsumoId);
        var abonoDb = await env.Context.Abonos.SingleAsync(a => a.Id == abonoErroneo.AbonoId);

        abonoDb.Anulado.Should().BeTrue();
        abonoDb.MotivoAnulacion.Should().Be("Transferencia rechazada");

        c1.SaldoPendiente.Should().Be(6.00m);
        c1.Estado.Should().Be(EstadoConsumo.Parcial);
        c2.SaldoPendiente.Should().Be(10.00m);
        c2.Estado.Should().Be(EstadoConsumo.Pendiente);

        var detalle = await env.ClienteService.ObtenerDetalleAsync(clienteId);
        detalle.SaldoPendiente.Should().Be(16.00m);
    }
}
