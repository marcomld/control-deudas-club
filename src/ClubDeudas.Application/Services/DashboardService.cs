using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IClubDeudasDbContext _context;
    private readonly IRelojSistema _reloj;
    private readonly IConfiguracionService _configuracionService;

    public DashboardService(
        IClubDeudasDbContext context,
        IRelojSistema reloj,
        IConfiguracionService configuracionService)
    {
        _context = context;
        _reloj = reloj;
        _configuracionService = configuracionService;
    }

    public async Task<DashboardResumenDto> ObtenerResumenAsync(CancellationToken cancellationToken = default)
    {
        var config = await _configuracionService.ObtenerAsync(cancellationToken);
        var hoy = _reloj.HoyLocal;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var inicioMesSiguiente = inicioMes.AddMonths(1);
        var inicioManana = hoy.AddDays(1);

        var clientes = await _context.Clientes
            .AsNoTracking()
            .Where(c => c.Activo)
            .Include(c => c.Consumos)
            .ToListAsync(cancellationToken);

        var abonosMes = await _context.Abonos
            .AsNoTracking()
            .Where(a => !a.Anulado && a.FechaAbono >= inicioMes && a.FechaAbono < inicioMesSiguiente)
            .Select(a => new { a.FechaAbono, a.MontoTotal })
            .ToListAsync(cancellationToken);

        var cobradoMes = CalculoFinancieroHelper.RedondearMoneda(abonosMes.Sum(a => a.MontoTotal));
        var cobradoHoy = CalculoFinancieroHelper.RedondearMoneda(
            abonosMes
                .Where(a => a.FechaAbono >= hoy && a.FechaAbono < inicioManana)
                .Sum(a => a.MontoTotal));

        decimal totalPorCobrar = 0m;
        int clientesConDeuda = 0;
        var alertasMora = new List<AlertaMoraDto>();

        foreach (var cliente in clientes)
        {
            var (saldo, estado, diasAtraso, _) = CalculoFinancieroHelper.EvaluarEstadoCliente(
                cliente.Consumos,
                hoy,
                config.DiasUmbralMora);

            if (saldo > 0m)
            {
                totalPorCobrar = CalculoFinancieroHelper.RedondearMoneda(totalPorCobrar + saldo);
                clientesConDeuda++;
            }

            if (estado == EstadoCliente.EnMora)
            {
                var fechaMasAntigua = cliente.Consumos
                    .Where(c => !c.Anulado && c.SaldoPendiente > 0m)
                    .Min(c => c.FechaConsumo);

                alertasMora.Add(new AlertaMoraDto(
                    cliente.Id,
                    cliente.NombreCompleto,
                    cliente.Telefono,
                    saldo,
                    diasAtraso,
                    fechaMasAntigua));
            }
        }

        var alertasOrdenadas = alertasMora
            .OrderByDescending(a => a.DiasAtraso)
            .ThenByDescending(a => a.SaldoPendiente)
            .ToList();

        return new DashboardResumenDto(
            config.NombreClub,
            config.MonedaSimbolo,
            config.DiasUmbralMora,
            totalPorCobrar,
            cobradoHoy,
            cobradoMes,
            clientes.Count,
            clientesConDeuda,
            alertasOrdenadas.Count,
            alertasOrdenadas);
    }
}
