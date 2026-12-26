using System.Globalization;
using System.Text;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Domain.Enums;

namespace ClubDeudas.Infrastructure.Services;

/// <summary>
/// Generador PDF 1.4 puro (sin dependencias nativas) compatible con Linux, Windows, macOS y Android MAUI.
/// Utiliza fuentes estándar Type1 Helvetica y Helvetica-Bold con codificación WinAnsiEncoding para tildes y ñ.
/// </summary>
internal static class GeneradorPdfEstadoCuenta
{
    private const float PageWidth = 595f;  // A4
    private const float PageHeight = 842f;
    private const float MarginLeft = 42f;
    private const float MarginRight = 42f;
    private const float BottomMargin = 50f;

    public static byte[] Generar(
        ClienteDetalleDto cliente,
        ConfiguracionSistemaDto config,
        DateTime fechaEmision)
    {
        var paginas = new List<StringBuilder>();
        var actual = new StringBuilder();
        paginas.Add(actual);
        float y = PageHeight - 48f;

        void NuevaPagina()
        {
            actual = new StringBuilder();
            paginas.Add(actual);
            y = PageHeight - 48f;
        }

        void AsegurarEspacio(float requerido)
        {
            if (y - requerido < BottomMargin)
            {
                NuevaPagina();
            }
        }

        // Encabezado superior con banda teal
        actual.AppendLine("0.059 0.463 0.431 rg");
        actual.AppendLine(Formatear($"{MarginLeft} {y - 44f} {PageWidth - MarginLeft - MarginRight} 52 re f"));
        actual.AppendLine("1 1 1 rg");
        EscribirTexto(actual, "F2", 15, MarginLeft + 12f, y - 14f, config.NombreClub);
        EscribirTexto(actual, "F1", 10, MarginLeft + 12f, y - 32f, "Estado de Cuenta del Cliente");
        EscribirTexto(actual, "F1", 9, PageWidth - MarginRight - 165f, y - 16f, $"Emitido: {fechaEmision:dd/MM/yyyy HH:mm}");
        actual.AppendLine("0.06 0.09 0.16 rg");
        y -= 66f;

        // Datos del cliente + saldo total
        EscribirTexto(actual, "F2", 13, MarginLeft, y, cliente.NombreCompleto);
        var estadoTexto = cliente.Estado switch
        {
            EstadoCliente.AlDia => "Estado: Al dia",
            EstadoCliente.EnMora => $"Estado: En mora ({cliente.DiasAtrasoMaximo} dias de atraso)",
            _ => "Estado: Pendiente"
        };
        EscribirTexto(actual, "F1", 10, MarginLeft, y - 16f,
            $"Telefono: {(string.IsNullOrWhiteSpace(cliente.Telefono) ? "No registrado" : cliente.Telefono)}   |   {estadoTexto}");

        if (!string.IsNullOrWhiteSpace(cliente.Notas))
        {
            EscribirTexto(actual, "F1", 9, MarginLeft, y - 30f, $"Notas: {Truncar(cliente.Notas, 90)}");
        }

        // Caja de saldo total
        actual.AppendLine("0.945 0.961 0.976 rg");
        actual.AppendLine(Formatear($"{PageWidth - MarginRight - 170f} {y - 34f} 170 46 re f"));
        actual.AppendLine("0.886 0.910 0.941 RG 0.8 w");
        actual.AppendLine(Formatear($"{PageWidth - MarginRight - 170f} {y - 34f} 170 46 re S"));
        actual.AppendLine("0.28 0.33 0.41 rg");
        EscribirTexto(actual, "F1", 8.5f, PageWidth - MarginRight - 158f, y - 2f, "SALDO PENDIENTE TOTAL");
        if (cliente.SaldoPendiente > 0m)
        {
            actual.AppendLine("0.863 0.149 0.149 rg");
        }
        else
        {
            actual.AppendLine("0.020 0.588 0.412 rg");
        }
        EscribirTexto(actual, "F2", 15, PageWidth - MarginRight - 158f, y - 22f,
            $"{config.MonedaSimbolo}{cliente.SaldoPendiente.ToString("N2", CultureInfo.InvariantCulture)}");
        actual.AppendLine("0.06 0.09 0.16 rg");
        y -= 56f;

        // Línea separadora
        DibujarLinea(actual, MarginLeft, y, PageWidth - MarginRight, y);
        y -= 20f;

        // Sección 1: Deudas Activas
        EscribirTexto(actual, "F2", 11.5f, MarginLeft, y, $"Deudas Activas ({cliente.DeudasActivas.Count})");
        y -= 16f;

        if (cliente.DeudasActivas.Count == 0)
        {
            EscribirTexto(actual, "F1", 9.5f, MarginLeft, y, "El cliente no tiene consumos con saldo pendiente.");
            y -= 20f;
        }
        else
        {
            EscribirCabeceraDeudas(actual, y);
            y -= 16f;

            foreach (var deuda in cliente.DeudasActivas)
            {
                AsegurarEspacio(22f);
                EscribirTexto(actual, "F1", 9, MarginLeft, y, deuda.FechaConsumo.ToString("dd/MM/yyyy"));
                EscribirTexto(actual, "F1", 9, MarginLeft + 74f, y, $"{config.MonedaSimbolo}{deuda.MontoTotal.ToString("N2", CultureInfo.InvariantCulture)}");
                EscribirTexto(actual, "F2", 9, MarginLeft + 148f, y, $"{config.MonedaSimbolo}{deuda.SaldoPendiente.ToString("N2", CultureInfo.InvariantCulture)}");
                EscribirTexto(actual, "F1", 9, MarginLeft + 225f, y, $"{deuda.Estado} ({deuda.DiasAntiguedad}d)");
                EscribirTexto(actual, "F1", 8.5f, MarginLeft + 320f, y, Truncar(deuda.Nota ?? "-", 42));
                y -= 15f;
            }

            y -= 8f;
        }

        // Sección 2: Historial de Movimientos
        AsegurarEspacio(45f);
        DibujarLinea(actual, MarginLeft, y, PageWidth - MarginRight, y);
        y -= 20f;
        EscribirTexto(actual, "F2", 11.5f, MarginLeft, y, $"Historial de Movimientos ({cliente.HistorialMovimientos.Count})");
        y -= 16f;

        if (cliente.HistorialMovimientos.Count == 0)
        {
            EscribirTexto(actual, "F1", 9.5f, MarginLeft, y, "No se registran movimientos para este cliente.");
        }
        else
        {
            EscribirCabeceraHistorial(actual, y);
            y -= 16f;

            foreach (var mov in cliente.HistorialMovimientos)
            {
                AsegurarEspacio(28f);
                var signo = mov.Tipo == "Abono" ? "-" : "+";
                var estado = mov.Anulado
                    ? "ANULADO"
                    : mov.Tipo == "Abono"
                        ? $"{mov.MetodoPago}/{mov.ModoAplicacion}"
                        : mov.EstadoConsumo?.ToString() ?? string.Empty;

                EscribirTexto(actual, "F1", 8.5f, MarginLeft, y, mov.Fecha.ToString("dd/MM/yyyy HH:mm"));
                EscribirTexto(actual, "F2", 8.5f, MarginLeft + 92f, y, mov.Tipo);
                EscribirTexto(actual, "F2", 8.5f, MarginLeft + 146f, y,
                    $"{signo}{config.MonedaSimbolo}{mov.Monto.ToString("N2", CultureInfo.InvariantCulture)}");
                EscribirTexto(actual, "F1", 8.5f, MarginLeft + 215f, y, Truncar(estado, 22));
                EscribirTexto(actual, "F1", 8.5f, MarginLeft + 325f, y, Truncar(mov.Nota ?? "-", 40));
                y -= 14f;

                if (mov.Anulado && !string.IsNullOrWhiteSpace(mov.MotivoAnulacion))
                {
                    AsegurarEspacio(16f);
                    EscribirTexto(actual, "F1", 8f, MarginLeft + 16f, y, $"Motivo anulacion: {Truncar(mov.MotivoAnulacion, 85)}");
                    y -= 12f;
                }
            }
        }

        // Pie de página en todas las páginas
        for (int i = 0; i < paginas.Count; i++)
        {
            var sb = paginas[i];
            sb.AppendLine("0.45 0.50 0.58 rg");
            EscribirTexto(sb, "F1", 8f, MarginLeft, 26f,
                $"{config.NombreClub} - Documento generado automaticamente  |  Pagina {i + 1} de {paginas.Count}");
        }

        return EnsamblarDocumentoPdf(paginas);
    }

    private static void EscribirCabeceraDeudas(StringBuilder sb, float y)
    {
        sb.AppendLine("0.35 0.40 0.48 rg");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft, y, "Fecha");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 74f, y, "Original");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 148f, y, "Pendiente");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 225f, y, "Estado");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 320f, y, "Nota");
        sb.AppendLine("0.06 0.09 0.16 rg");
    }

    private static void EscribirCabeceraHistorial(StringBuilder sb, float y)
    {
        sb.AppendLine("0.35 0.40 0.48 rg");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft, y, "Fecha");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 92f, y, "Tipo");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 146f, y, "Monto");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 215f, y, "Detalle");
        EscribirTexto(sb, "F2", 8.5f, MarginLeft + 325f, y, "Nota");
        sb.AppendLine("0.06 0.09 0.16 rg");
    }

    private static void DibujarLinea(StringBuilder sb, float x1, float y1, float x2, float y2)
    {
        sb.AppendLine("0.85 0.88 0.92 RG 0.7 w");
        sb.AppendLine(Formatear($"{x1} {y1} m {x2} {y2} l S"));
    }

    private static void EscribirTexto(StringBuilder sb, string fuente, float tamano, float x, float y, string texto)
    {
        sb.AppendLine("BT");
        sb.AppendLine(Formatear($"/{fuente} {tamano} Tf"));
        sb.AppendLine(Formatear($"1 0 0 1 {x} {y} Tm"));
        sb.AppendLine($"({EscaparPdfWinAnsi(texto)}) Tj");
        sb.AppendLine("ET");
    }

    private static string EscaparPdfWinAnsi(string texto)
    {
        var sb = new StringBuilder(texto.Length + 16);
        foreach (var ch in texto)
        {
            if (ch == '\\' || ch == '(' || ch == ')')
            {
                sb.Append('\\').Append(ch);
            }
            else if (ch >= 32 && ch <= 126)
            {
                sb.Append(ch);
            }
            else if (ch >= 160 && ch <= 255)
            {
                // WinAnsiEncoding coincide con Latin-1 en el rango 160..255 (áéíóúñÁÉÍÓÚÑ¡¿)
                sb.Append('\\').Append(Convert.ToString((int)ch, 8).PadLeft(3, '0'));
            }
            else if (ch == '€')
            {
                sb.Append("\\200");
            }
            else
            {
                sb.Append(' ');
            }
        }
        return sb.ToString();
    }

    private static string Truncar(string valor, int max)
    {
        var limpio = valor.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return limpio.Length <= max ? limpio : limpio[..(max - 3)] + "...";
    }

    private static string Formatear(FormattableString s)
        => s.ToString(CultureInfo.InvariantCulture);

    private static byte[] EnsamblarDocumentoPdf(List<StringBuilder> paginas)
    {
        // Objetos fijos:
        // 1: Catalog
        // 2: Pages
        // 3: Font Helvetica (F1)
        // 4: Font Helvetica-Bold (F2)
        // Luego por cada página i: (5 + 2*i) = Page, (6 + 2*i) = Content stream
        var objetos = new List<byte[]>();

        var pageIds = Enumerable.Range(0, paginas.Count).Select(i => 5 + (i * 2)).ToList();
        var kids = string.Join(" ", pageIds.Select(id => $"{id} 0 R"));

        objetos.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
        objetos.Add(Encoding.ASCII.GetBytes($"<< /Type /Pages /Kids [ {kids} ] /Count {paginas.Count} >>"));
        objetos.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
        objetos.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

        for (int i = 0; i < paginas.Count; i++)
        {
            var contentId = 6 + (i * 2);
            var streamBytes = Encoding.ASCII.GetBytes(paginas[i].ToString());

            objetos.Add(Encoding.ASCII.GetBytes(
                Formatear($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>")));

            using var contentMs = new MemoryStream();
            var header = Encoding.ASCII.GetBytes($"<< /Length {streamBytes.Length} >>\nstream\n");
            var footer = Encoding.ASCII.GetBytes("endstream");
            contentMs.Write(header);
            contentMs.Write(streamBytes);
            contentMs.Write(footer);
            objetos.Add(contentMs.ToArray());
        }

        using var pdf = new MemoryStream();
        var offsets = new List<long> { 0L };

        EscribirAscii(pdf, "%PDF-1.4\n%\u00e2\u00e3\u00cf\u00d3\n");

        for (int i = 0; i < objetos.Count; i++)
        {
            offsets.Add(pdf.Position);
            EscribirAscii(pdf, $"{i + 1} 0 obj\n");
            pdf.Write(objetos[i]);
            EscribirAscii(pdf, "\nendobj\n");
        }

        var xrefPos = pdf.Position;
        EscribirAscii(pdf, $"xref\n0 {objetos.Count + 1}\n");
        EscribirAscii(pdf, "0000000000 65535 f \n");
        for (int i = 1; i <= objetos.Count; i++)
        {
            EscribirAscii(pdf, $"{offsets[i]:D10} 00000 n \n");
        }

        EscribirAscii(pdf, $"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        return pdf.ToArray();
    }

    private static void EscribirAscii(Stream stream, string text)
    {
        var bytes = Encoding.Latin1.GetBytes(text);
        stream.Write(bytes);
    }
}
