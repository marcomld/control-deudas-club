using ClubDeudas.Application.DTOs;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using ClubDeudas.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.UnitTests.Services;

public class ConsumoServiceTests
{
    [Fact]
    public async Task RegistrarConsumoSinAbonoInicial_DebeQuedarPendienteYSinAbono()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("María Pérez"));

        var resultado = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 26, 9, 0, 0),
            10.50m,
            Nota: "Batido + té"));

        resultado.AbonoInicialId.Should().BeNull();
        resultado.SaldoPendienteConsumo.Should().Be(10.50m);
        resultado.EstadoConsumo.Should().Be(EstadoConsumo.Pendiente);

        (await env.Context.Abonos.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task RegistrarConsumoConPagoParcial_DebeCrearConsumoAbonoYAplicacionAtomicos()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Juan Torres"));

        var resultado = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 26, 9, 30, 0),
            12.00m,
            MontoAbonoInicial: 5.00m,
            MetodoPagoInicial: MetodoPago.Efectivo,
            Nota: "Combo energía"));

        resultado.AbonoInicialId.Should().NotBeNull();
        resultado.SaldoPendienteConsumo.Should().Be(7.00m);
        resultado.EstadoConsumo.Should().Be(EstadoConsumo.Parcial);

        var aplicacion = await env.Context.AplicacionesAbono.SingleAsync();
        aplicacion.ConsumoId.Should().Be(resultado.ConsumoId);
        aplicacion.AbonoId.Should().Be(resultado.AbonoInicialId!.Value);
        aplicacion.MontoAplicado.Should().Be(5.00m);
    }

    [Fact]
    public async Task RegistrarConsumoConPagoDelDia_NoDebeTocarDeudaAnteriorDelCliente()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Rosa Gómez"));

        // Deuda anterior de $15.00
        var deudaAnterior = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 18, 10, 0, 0),
            15.00m,
            Nota: "Consumo semana pasada"));

        // Consumo de hoy de $6.50 pagado totalmente en el momento
        var consumoHoy = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 26, 10, 0, 0),
            6.50m,
            MontoAbonoInicial: 6.50m,
            MetodoPagoInicial: MetodoPago.Transferencia,
            Nota: "Batido del día"));

        consumoHoy.EstadoConsumo.Should().Be(EstadoConsumo.Pagado);
        consumoHoy.SaldoPendienteConsumo.Should().Be(0m);

        var consumoAntiguoDb = await env.Context.Consumos.SingleAsync(c => c.Id == deudaAnterior.ConsumoId);
        consumoAntiguoDb.SaldoPendiente.Should().Be(15.00m);
        consumoAntiguoDb.Estado.Should().Be(EstadoConsumo.Pendiente);

        var detalle = await env.ClienteService.ObtenerDetalleAsync(clienteId);
        detalle.SaldoPendiente.Should().Be(15.00m);
        detalle.DeudasActivas.Should().HaveCount(1);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5, 0)]
    [InlineData(10, -1)]
    [InlineData(10, 12)]
    public async Task RegistrarConsumoConMontosInvalidos_DebeLanzarReglaNegocioException(decimal montoTotal, decimal abonoInicial)
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Luis Mora"));

        var accion = () => env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 26),
            montoTotal,
            abonoInicial));

        await accion.Should().ThrowAsync<ReglaNegocioException>();
    }

    [Fact]
    public async Task AnularConsumoSinAbonosActivos_DebeMarcarAnuladoYAuditar()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Elena Silva"));
        var consumo = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 25),
            9.00m));

        await env.ConsumoService.AnularAsync(new AnularMovimientoRequest(consumo.ConsumoId, "Registrado por error"));

        var consumoDb = await env.Context.Consumos.SingleAsync(c => c.Id == consumo.ConsumoId);
        consumoDb.Anulado.Should().BeTrue();
        consumoDb.Estado.Should().Be(EstadoConsumo.Anulado);
        consumoDb.SaldoPendiente.Should().Be(0m);
        consumoDb.MotivoAnulacion.Should().Be("Registrado por error");

        var logAnulacion = await env.Context.LogsAuditoria
            .FirstOrDefaultAsync(l => l.Entidad == "Consumo" && l.EntidadId == consumo.ConsumoId.ToString() && l.Accion == "Anular");
        logAnulacion.Should().NotBeNull();
    }

    [Fact]
    public async Task AnularConsumoConAbonoActivo_DebeBloquearHastaAnularElAbono()
    {
        using var env = new EntornoFinancieroPrueba();
        var clienteId = await env.ClienteService.CrearAsync(new CrearClienteRequest("Sofía Vera"));
        var consumo = await env.ConsumoService.RegistrarAsync(new RegistrarConsumoRequest(
            clienteId,
            new DateTime(2026, 12, 26),
            10.00m,
            MontoAbonoInicial: 4.00m));

        var intentoBloqueado = () => env.ConsumoService.AnularAsync(
            new AnularMovimientoRequest(consumo.ConsumoId, "Error de monto"));
        await intentoBloqueado.Should().ThrowAsync<ReglaNegocioException>()
            .WithMessage("*abonos activos*");

        // Luego de anular el abono asociado, sí debe permitir anular el consumo
        await env.AbonoService.AnularAsync(new AnularMovimientoRequest(consumo.AbonoInicialId!.Value, "Reverso de pago"));
        await env.ConsumoService.AnularAsync(new AnularMovimientoRequest(consumo.ConsumoId, "Error de monto"));

        var detalle = await env.ClienteService.ObtenerDetalleAsync(clienteId);
        detalle.SaldoPendiente.Should().Be(0m);
        detalle.Estado.Should().Be(EstadoCliente.AlDia);
    }
}
