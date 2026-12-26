using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class ConsumoService : IConsumoService
{
    private readonly IClubDeudasDbContext _context;
    private readonly IRelojSistema _reloj;

    public ConsumoService(IClubDeudasDbContext context, IRelojSistema reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<RegistrarConsumoResult> RegistrarAsync(
        RegistrarConsumoRequest request,
        CancellationToken cancellationToken = default)
    {
        var montoTotal = CalculoFinancieroHelper.RedondearMoneda(request.MontoTotal);
        var montoAbonoInicial = CalculoFinancieroHelper.RedondearMoneda(request.MontoAbonoInicial);

        if (montoTotal <= 0m)
        {
            throw new ReglaNegocioException("El monto del consumo debe ser mayor a cero.");
        }

        if (montoAbonoInicial < 0m)
        {
            throw new ReglaNegocioException("El monto del abono inicial no puede ser negativo.");
        }

        if (montoAbonoInicial > montoTotal)
        {
            throw new ReglaNegocioException("El abono inicial no puede superar el monto total del consumo. Si el cliente entrega un pago adicional para deudas anteriores, regístrelo como un Abono separado.");
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.Id == request.ClienteId, cancellationToken);

        if (cliente is null)
        {
            throw new ReglaNegocioException("El cliente especificado no existe.");
        }

        if (!cliente.Activo)
        {
            throw new ReglaNegocioException("No se pueden registrar consumos para un cliente inactivo.");
        }

        var nota = string.IsNullOrWhiteSpace(request.Nota) ? null : request.Nota.Trim();
        if (nota is not null && nota.Length > 500)
        {
            throw new ReglaNegocioException("La nota del consumo no puede superar los 500 caracteres.");
        }

        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        var consumo = new Consumo
        {
            Id = Guid.NewGuid(),
            ClienteId = request.ClienteId,
            FechaConsumo = request.FechaConsumo,
            MontoTotal = montoTotal,
            SaldoPendiente = CalculoFinancieroHelper.RedondearMoneda(montoTotal - montoAbonoInicial),
            Nota = nota,
            Anulado = false
        };
        consumo.ActualizarEstado();

        _context.Consumos.Add(consumo);

        Guid? abonoInicialId = null;

        if (montoAbonoInicial > 0m)
        {
            var notaAbono = string.IsNullOrWhiteSpace(request.NotaAbonoInicial)
                ? "Pago inicial del consumo"
                : request.NotaAbonoInicial.Trim();

            if (notaAbono.Length > 500)
            {
                throw new ReglaNegocioException("La nota del abono inicial no puede superar los 500 caracteres.");
            }

            var abono = new Abono
            {
                Id = Guid.NewGuid(),
                ClienteId = request.ClienteId,
                FechaAbono = request.FechaConsumo,
                MontoTotal = montoAbonoInicial,
                MetodoPago = request.MetodoPagoInicial,
                ModoAplicacion = ModoAplicacionAbono.Manual,
                Nota = notaAbono,
                Anulado = false
            };

            var aplicacion = new AplicacionAbono
            {
                Id = Guid.NewGuid(),
                AbonoId = abono.Id,
                ConsumoId = consumo.Id,
                MontoAplicado = montoAbonoInicial,
                FechaAplicacion = _reloj.AhoraUtc
            };

            _context.Abonos.Add(abono);
            _context.AplicacionesAbono.Add(aplicacion);
            abonoInicialId = abono.Id;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        return new RegistrarConsumoResult(
            consumo.Id,
            abonoInicialId,
            consumo.SaldoPendiente,
            consumo.Estado);
    }

    public async Task AnularAsync(
        AnularMovimientoRequest request,
        CancellationToken cancellationToken = default)
    {
        var motivo = request.MotivoAnulacion?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ReglaNegocioException("El motivo de anulación es obligatorio.");
        }

        if (motivo.Length > 300)
        {
            throw new ReglaNegocioException("El motivo de anulación no puede superar los 300 caracteres.");
        }

        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        var consumo = await _context.Consumos
            .Include(c => c.Aplicaciones)
                .ThenInclude(ap => ap.Abono)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (consumo is null)
        {
            throw new ReglaNegocioException("El consumo especificado no existe.");
        }

        if (consumo.Anulado)
        {
            throw new ReglaNegocioException("El consumo ya se encuentra anulado.");
        }

        var tieneAbonosActivos = consumo.Aplicaciones.Any(ap => !ap.Abono.Anulado);
        if (tieneAbonosActivos)
        {
            throw new ReglaNegocioException("No se puede anular un consumo que tiene abonos activos aplicados. Anule primero el o los abonos relacionados.");
        }

        consumo.Anulado = true;
        consumo.MotivoAnulacion = motivo;
        consumo.SaldoPendiente = 0m;
        consumo.ActualizarEstado();

        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }
}
