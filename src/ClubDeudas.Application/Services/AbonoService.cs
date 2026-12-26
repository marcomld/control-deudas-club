using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class AbonoService : IAbonoService
{
    private readonly IClubDeudasDbContext _context;
    private readonly IRelojSistema _reloj;

    public AbonoService(IClubDeudasDbContext context, IRelojSistema reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task<IReadOnlyList<VistaPreviaAplicacionDto>> CalcularVistaPreviaFifoAsync(
        Guid clienteId,
        decimal montoAbono,
        CancellationToken cancellationToken = default)
    {
        var monto = CalculoFinancieroHelper.RedondearMoneda(montoAbono);
        if (monto <= 0m)
        {
            return Array.Empty<VistaPreviaAplicacionDto>();
        }

        var deudasPendientes = await _context.Consumos
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId && !c.Anulado && c.SaldoPendiente > 0m)
            .OrderBy(c => c.FechaConsumo)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        return ConstruirDistribucionFifo(deudasPendientes, monto);
    }

    public async Task<RegistrarAbonoResult> RegistrarAsync(
        RegistrarAbonoRequest request,
        CancellationToken cancellationToken = default)
    {
        var montoTotal = CalculoFinancieroHelper.RedondearMoneda(request.MontoTotal);
        if (montoTotal <= 0m)
        {
            throw new ReglaNegocioException("El monto del abono debe ser mayor a cero.");
        }

        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.Id == request.ClienteId, cancellationToken);

        if (cliente is null)
        {
            throw new ReglaNegocioException("El cliente especificado no existe.");
        }

        if (!cliente.Activo)
        {
            throw new ReglaNegocioException("No se pueden registrar abonos para un cliente inactivo.");
        }

        var nota = string.IsNullOrWhiteSpace(request.Nota) ? null : request.Nota.Trim();
        if (nota is not null && nota.Length > 500)
        {
            throw new ReglaNegocioException("La nota del abono no puede superar los 500 caracteres.");
        }

        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        var deudasPendientes = await _context.Consumos
            .Where(c => c.ClienteId == request.ClienteId && !c.Anulado && c.SaldoPendiente > 0m)
            .OrderBy(c => c.FechaConsumo)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        var saldoTotalCliente = CalculoFinancieroHelper.RedondearMoneda(
            deudasPendientes.Sum(c => c.SaldoPendiente));

        if (saldoTotalCliente <= 0m)
        {
            throw new ReglaNegocioException("El cliente no tiene deudas pendientes por abonar.");
        }

        if (montoTotal > saldoTotalCliente)
        {
            throw new ReglaNegocioException(
                $"El abono ({montoTotal:0.00}) supera la deuda pendiente del cliente ({saldoTotalCliente:0.00}). Registre primero un consumo nuevo si corresponde.");
        }

        IReadOnlyList<VistaPreviaAplicacionDto> distribucion;
        if (request.ModoAplicacion == ModoAplicacionAbono.FIFO)
        {
            distribucion = ConstruirDistribucionFifo(deudasPendientes, montoTotal);
        }
        else
        {
            distribucion = ValidarYConstruirDistribucionManual(deudasPendientes, montoTotal, request.AplicacionesManuales);
        }

        var abono = new Abono
        {
            Id = Guid.NewGuid(),
            ClienteId = request.ClienteId,
            FechaAbono = request.FechaAbono,
            MontoTotal = montoTotal,
            MetodoPago = request.MetodoPago,
            ModoAplicacion = request.ModoAplicacion,
            Nota = nota,
            Anulado = false
        };

        _context.Abonos.Add(abono);

        var consumosPorId = deudasPendientes.ToDictionary(c => c.Id);
        var fechaAplicacion = _reloj.AhoraUtc;

        foreach (var item in distribucion)
        {
            var consumo = consumosPorId[item.ConsumoId];
            consumo.SaldoPendiente = CalculoFinancieroHelper.RedondearMoneda(consumo.SaldoPendiente - item.MontoAAplicar);
            consumo.ActualizarEstado();

            _context.AplicacionesAbono.Add(new AplicacionAbono
            {
                Id = Guid.NewGuid(),
                AbonoId = abono.Id,
                ConsumoId = consumo.Id,
                MontoAplicado = item.MontoAAplicar,
                FechaAplicacion = fechaAplicacion
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        var saldoRestante = CalculoFinancieroHelper.RedondearMoneda(saldoTotalCliente - montoTotal);

        return new RegistrarAbonoResult(
            abono.Id,
            montoTotal,
            saldoRestante,
            distribucion);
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

        var abono = await _context.Abonos
            .Include(a => a.Aplicaciones)
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken);

        if (abono is null)
        {
            throw new ReglaNegocioException("El abono especificado no existe.");
        }

        if (abono.Anulado)
        {
            throw new ReglaNegocioException("El abono ya se encuentra anulado.");
        }

        var consumosAfectadosIds = abono.Aplicaciones
            .Select(ap => ap.ConsumoId)
            .Distinct()
            .ToList();

        var consumosAfectados = await _context.Consumos
            .Include(c => c.Aplicaciones)
                .ThenInclude(ap => ap.Abono)
            .Where(c => consumosAfectadosIds.Contains(c.Id))
            .ToListAsync(cancellationToken);

        abono.Anulado = true;
        abono.MotivoAnulacion = motivo;

        foreach (var consumo in consumosAfectados)
        {
            CalculoFinancieroHelper.RecalcularSaldoConsumo(consumo);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    private static IReadOnlyList<VistaPreviaAplicacionDto> ConstruirDistribucionFifo(
        List<Consumo> deudasOrdenadas,
        decimal montoAbono)
    {
        var resultado = new List<VistaPreviaAplicacionDto>();
        var restante = montoAbono;

        foreach (var consumo in deudasOrdenadas)
        {
            if (restante <= 0m)
            {
                break;
            }

            var aplicar = CalculoFinancieroHelper.RedondearMoneda(Math.Min(restante, consumo.SaldoPendiente));
            if (aplicar <= 0m)
            {
                continue;
            }

            var saldoResultante = CalculoFinancieroHelper.RedondearMoneda(consumo.SaldoPendiente - aplicar);
            resultado.Add(new VistaPreviaAplicacionDto(
                consumo.Id,
                consumo.FechaConsumo,
                consumo.Nota,
                consumo.SaldoPendiente,
                aplicar,
                saldoResultante));

            restante = CalculoFinancieroHelper.RedondearMoneda(restante - aplicar);
        }

        return resultado;
    }

    private static IReadOnlyList<VistaPreviaAplicacionDto> ValidarYConstruirDistribucionManual(
        List<Consumo> deudasPendientes,
        decimal montoTotal,
        IReadOnlyList<AplicacionManualItem>? aplicacionesManuales)
    {
        if (aplicacionesManuales is null || aplicacionesManuales.Count == 0)
        {
            throw new ReglaNegocioException("En modo manual debe especificar al menos un consumo al cual aplicar el abono.");
        }

        var consumosPorId = deudasPendientes.ToDictionary(c => c.Id);
        var vistos = new HashSet<Guid>();
        var resultado = new List<VistaPreviaAplicacionDto>(aplicacionesManuales.Count);
        decimal sumaManual = 0m;

        foreach (var item in aplicacionesManuales)
        {
            if (!vistos.Add(item.ConsumoId))
            {
                throw new ReglaNegocioException("No se puede repetir el mismo consumo en la distribución manual.");
            }

            var montoAplicar = CalculoFinancieroHelper.RedondearMoneda(item.MontoAplicado);
            if (montoAplicar <= 0m)
            {
                throw new ReglaNegocioException("Cada monto aplicado manualmente debe ser mayor a cero.");
            }

            if (!consumosPorId.TryGetValue(item.ConsumoId, out var consumo))
            {
                throw new ReglaNegocioException("Uno de los consumos seleccionados no existe, no pertenece al cliente o ya no tiene saldo pendiente.");
            }

            if (montoAplicar > consumo.SaldoPendiente)
            {
                throw new ReglaNegocioException(
                    $"El monto aplicado ({montoAplicar:0.00}) supera el saldo pendiente del consumo ({consumo.SaldoPendiente:0.00}).");
            }

            sumaManual = CalculoFinancieroHelper.RedondearMoneda(sumaManual + montoAplicar);

            resultado.Add(new VistaPreviaAplicacionDto(
                consumo.Id,
                consumo.FechaConsumo,
                consumo.Nota,
                consumo.SaldoPendiente,
                montoAplicar,
                CalculoFinancieroHelper.RedondearMoneda(consumo.SaldoPendiente - montoAplicar)));
        }

        if (sumaManual != montoTotal)
        {
            throw new ReglaNegocioException(
                $"La suma de las aplicaciones manuales ({sumaManual:0.00}) debe coincidir exactamente con el monto total del abono ({montoTotal:0.00}).");
        }

        return resultado;
    }
}
