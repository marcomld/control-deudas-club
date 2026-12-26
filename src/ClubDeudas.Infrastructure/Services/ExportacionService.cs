using System.Globalization;
using System.Text;
using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Infrastructure.Services;

public class ExportacionService : IExportacionService
{
    private readonly IClubDeudasDbContext _context;
    private readonly IClienteService _clienteService;
    private readonly IConfiguracionService _configuracionService;
    private readonly IRelojSistema _reloj;

    public ExportacionService(
        IClubDeudasDbContext context,
        IClienteService clienteService,
        IConfiguracionService configuracionService,
        IRelojSistema reloj)
    {
        _context = context;
        _clienteService = clienteService;
        _configuracionService = configuracionService;
        _reloj = reloj;
    }

    public async Task<ArchivoExportadoDto> ExportarEstadoCuentaPdfAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var detalle = await _clienteService.ObtenerDetalleAsync(clienteId, cancellationToken);
        var config = await _configuracionService.ObtenerAsync(cancellationToken);
        var bytes = GeneradorPdfEstadoCuenta.Generar(detalle, config, _reloj.AhoraUtc);

        var slugNombre = SanitizarNombreArchivo(detalle.NombreCompleto);
        var nombreArchivo = $"estado_cuenta_{slugNombre}_{_reloj.AhoraUtc:yyyyMMdd}.pdf";

        return new ArchivoExportadoDto(nombreArchivo, "application/pdf", bytes);
    }

    public async Task<ArchivoExportadoDto> ExportarMovimientosCsvAsync(
        Guid? clienteId = null,
        CancellationToken cancellationToken = default)
    {
        var consumosQuery = _context.Consumos
            .AsNoTracking()
            .Include(c => c.Cliente)
            .AsQueryable();

        var abonosQuery = _context.Abonos
            .AsNoTracking()
            .Include(a => a.Cliente)
            .AsQueryable();

        if (clienteId.HasValue)
        {
            consumosQuery = consumosQuery.Where(c => c.ClienteId == clienteId.Value);
            abonosQuery = abonosQuery.Where(a => a.ClienteId == clienteId.Value);
        }

        var consumos = await consumosQuery.ToListAsync(cancellationToken);
        var abonos = await abonosQuery.ToListAsync(cancellationToken);

        var filas = consumos.Select(c => new
        {
            Fecha = c.FechaConsumo,
            Cliente = c.Cliente.NombreCompleto,
            Tipo = "Consumo",
            Monto = c.MontoTotal,
            SaldoPendiente = (decimal?)c.SaldoPendiente,
            Estado = c.Anulado ? "Anulado" : c.Estado.ToString(),
            MetodoPago = "",
            ModoAplicacion = "",
            Nota = c.Nota ?? "",
            MotivoAnulacion = c.MotivoAnulacion ?? ""
        })
        .Concat(abonos.Select(a => new
        {
            Fecha = a.FechaAbono,
            Cliente = a.Cliente.NombreCompleto,
            Tipo = "Abono",
            Monto = a.MontoTotal,
            SaldoPendiente = (decimal?)null,
            Estado = a.Anulado ? "Anulado" : "Aplicado",
            MetodoPago = a.MetodoPago.ToString(),
            ModoAplicacion = a.ModoAplicacion.ToString(),
            Nota = a.Nota ?? "",
            MotivoAnulacion = a.MotivoAnulacion ?? ""
        }))
        .OrderByDescending(f => f.Fecha)
        .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Fecha,Cliente,Tipo,Monto,SaldoPendiente,Estado,MetodoPago,ModoAplicacion,Nota,MotivoAnulacion");

        foreach (var fila in filas)
        {
            sb.Append(EscaparCsv(fila.Fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))).Append(',');
            sb.Append(EscaparCsv(fila.Cliente)).Append(',');
            sb.Append(EscaparCsv(fila.Tipo)).Append(',');
            sb.Append(fila.Monto.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(fila.SaldoPendiente?.ToString("0.00", CultureInfo.InvariantCulture) ?? "").Append(',');
            sb.Append(EscaparCsv(fila.Estado)).Append(',');
            sb.Append(EscaparCsv(fila.MetodoPago)).Append(',');
            sb.Append(EscaparCsv(fila.ModoAplicacion)).Append(',');
            sb.Append(EscaparCsv(fila.Nota)).Append(',');
            sb.AppendLine(EscaparCsv(fila.MotivoAnulacion));
        }

        // UTF-8 con BOM para compatibilidad directa con Excel y caracteres en español
        var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        var preamble = utf8Bom.GetPreamble();
        var body = utf8Bom.GetBytes(sb.ToString());
        var bytes = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);

        var prefijo = clienteId.HasValue ? "movimientos_cliente" : "movimientos_club";
        var nombreArchivo = $"{prefijo}_{_reloj.AhoraUtc:yyyyMMdd_HHmm}.csv";

        return new ArchivoExportadoDto(nombreArchivo, "text/csv; charset=utf-8", bytes);
    }

    private static string EscaparCsv(string valor)
    {
        if (valor.Contains(',') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r'))
        {
            return $"\"{valor.Replace("\"", "\"\"")}\"";
        }
        return valor;
    }

    private static string SanitizarNombreArchivo(string nombre)
    {
        var normalizado = nombre.Trim().Normalize(NormalizationForm.FormD);
        var sinTildes = normalizado
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '_');

        var limpio = new string(sinTildes.ToArray()).Trim('_');
        while (limpio.Contains("__", StringComparison.Ordinal))
        {
            limpio = limpio.Replace("__", "_", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(limpio) ? "cliente" : limpio;
    }
}
