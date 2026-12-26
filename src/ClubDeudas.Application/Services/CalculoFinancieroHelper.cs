using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Application.Services;

/// <summary>
/// Funciones puras para cálculos financieros con precisión decimal exacta.
/// </summary>
internal static class CalculoFinancieroHelper
{
    public static decimal RedondearMoneda(decimal monto)
        => Math.Round(monto, 2, MidpointRounding.AwayFromZero);

    public static int CalcularDiasAntiguedad(DateTime fechaConsumo, DateTime fechaReferencia)
    {
        var dias = (fechaReferencia.Date - fechaConsumo.Date).Days;
        return dias > 0 ? dias : 0;
    }

    public static (decimal SaldoTotal, EstadoCliente Estado, int DiasAtrasoMaximo, int CantidadDeudasActivas) EvaluarEstadoCliente(
        IEnumerable<Consumo> consumos,
        DateTime fechaReferencia,
        int diasUmbralMora)
    {
        var consumosActivosConSaldo = consumos
            .Where(c => !c.Anulado && c.SaldoPendiente > 0m)
            .ToList();

        if (consumosActivosConSaldo.Count == 0)
        {
            return (0m, EstadoCliente.AlDia, 0, 0);
        }

        var saldoTotal = RedondearMoneda(consumosActivosConSaldo.Sum(c => c.SaldoPendiente));
        if (saldoTotal <= 0m)
        {
            return (0m, EstadoCliente.AlDia, 0, 0);
        }

        var diasMax = consumosActivosConSaldo
            .Max(c => CalcularDiasAntiguedad(c.FechaConsumo, fechaReferencia));

        var estado = diasMax > diasUmbralMora
            ? EstadoCliente.EnMora
            : EstadoCliente.Pendiente;

        return (saldoTotal, estado, diasMax, consumosActivosConSaldo.Count);
    }

    public static void RecalcularSaldoConsumo(Consumo consumo)
    {
        if (consumo.Anulado)
        {
            consumo.SaldoPendiente = 0m;
            consumo.Estado = EstadoConsumo.Anulado;
            return;
        }

        var totalAplicado = RedondearMoneda(
            consumo.Aplicaciones
                .Where(ap => ap.Abono is null || !ap.Abono.Anulado)
                .Sum(ap => ap.MontoAplicado));

        consumo.SaldoPendiente = RedondearMoneda(Math.Max(0m, consumo.MontoTotal - totalAplicado));
        consumo.ActualizarEstado();
    }
}
