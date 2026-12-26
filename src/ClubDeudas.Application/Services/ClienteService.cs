using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Entities;
using ClubDeudas.Domain.Enums;
using ClubDeudas.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Application.Services;

public class ClienteService : IClienteService
{
    private readonly IClubDeudasDbContext _context;
    private readonly IRelojSistema _reloj;
    private readonly IConfiguracionService _configuracionService;

    public ClienteService(
        IClubDeudasDbContext context,
        IRelojSistema reloj,
        IConfiguracionService configuracionService)
    {
        _context = context;
        _reloj = reloj;
        _configuracionService = configuracionService;
    }

    public async Task<IReadOnlyList<ClienteResumenDto>> ObtenerListaAsync(
        FiltroClientesRequest? filtro = null,
        CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroClientesRequest();
        var config = await _configuracionService.ObtenerAsync(cancellationToken);
        var hoy = _reloj.HoyLocal;

        var query = _context.Clientes
            .AsNoTracking()
            .Include(c => c.Consumos)
            .Include(c => c.Abonos)
            .AsQueryable();

        if (!filtro.IncluirInactivos)
        {
            query = query.Where(c => c.Activo);
        }

        var clientes = await query.ToListAsync(cancellationToken);

        IEnumerable<Cliente> filtrados = clientes;

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var termino = filtro.Busqueda.Trim();
            filtrados = filtrados.Where(c =>
                c.NombreCompleto.Contains(termino, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(c.Telefono) && c.Telefono.Contains(termino, StringComparison.OrdinalIgnoreCase)));
        }

        var resumenes = filtrados
            .Select(c =>
            {
                var (saldo, estado, diasAtraso, cantidadDeudas) = CalculoFinancieroHelper.EvaluarEstadoCliente(
                    c.Consumos,
                    hoy,
                    config.DiasUmbralMora);

                var ultimoConsumo = c.Consumos
                    .Where(x => !x.Anulado)
                    .Select(x => (DateTime?)x.FechaConsumo)
                    .DefaultIfEmpty()
                    .Max();

                var ultimoAbono = c.Abonos
                    .Where(x => !x.Anulado)
                    .Select(x => (DateTime?)x.FechaAbono)
                    .DefaultIfEmpty()
                    .Max();

                DateTime? ultimoMovimiento = (ultimoConsumo, ultimoAbono) switch
                {
                    (not null, not null) => ultimoConsumo > ultimoAbono ? ultimoConsumo : ultimoAbono,
                    (not null, null) => ultimoConsumo,
                    (null, not null) => ultimoAbono,
                    _ => null
                };

                return new ClienteResumenDto(
                    c.Id,
                    c.NombreCompleto,
                    c.Telefono,
                    c.Notas,
                    c.Activo,
                    saldo,
                    estado,
                    diasAtraso,
                    ultimoMovimiento,
                    cantidadDeudas);
            })
            .Where(r => filtro.Estado switch
            {
                FiltroEstadoCliente.ConDeuda => r.SaldoPendiente > 0m,
                FiltroEstadoCliente.EnMora => r.Estado == EstadoCliente.EnMora,
                FiltroEstadoCliente.AlDia => r.Estado == EstadoCliente.AlDia,
                _ => true
            })
            .OrderByDescending(r => r.Estado == EstadoCliente.EnMora)
            .ThenByDescending(r => r.SaldoPendiente)
            .ThenBy(r => r.NombreCompleto, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return resumenes;
    }

    public async Task<ClienteDetalleDto> ObtenerDetalleAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var config = await _configuracionService.ObtenerAsync(cancellationToken);
        var hoy = _reloj.HoyLocal;

        var cliente = await _context.Clientes
            .AsNoTracking()
            .Include(c => c.Consumos)
            .Include(c => c.Abonos)
                .ThenInclude(a => a.Aplicaciones)
                    .ThenInclude(ap => ap.Consumo)
            .FirstOrDefaultAsync(c => c.Id == clienteId, cancellationToken);

        if (cliente is null)
        {
            throw new ReglaNegocioException("El cliente especificado no existe.");
        }

        var (saldo, estado, diasAtraso, _) = CalculoFinancieroHelper.EvaluarEstadoCliente(
            cliente.Consumos,
            hoy,
            config.DiasUmbralMora);

        var deudasActivas = cliente.Consumos
            .Where(c => !c.Anulado && c.SaldoPendiente > 0m)
            .OrderBy(c => c.FechaConsumo)
            .ThenBy(c => c.Id)
            .Select(c => new ConsumoDto(
                c.Id,
                c.ClienteId,
                c.FechaConsumo,
                c.MontoTotal,
                c.SaldoPendiente,
                c.Estado,
                c.Nota,
                c.Anulado,
                c.MotivoAnulacion,
                CalculoFinancieroHelper.CalcularDiasAntiguedad(c.FechaConsumo, hoy)))
            .ToList();

        var movimientosConsumos = cliente.Consumos.Select(c => new MovimientoHistorialDto(
            c.Id,
            "Consumo",
            c.FechaConsumo,
            c.MontoTotal,
            c.SaldoPendiente,
            c.Estado,
            null,
            null,
            c.Nota,
            c.Anulado,
            c.MotivoAnulacion,
            Array.Empty<DetalleAplicacionDto>()));

        var movimientosAbonos = cliente.Abonos.Select(a => new MovimientoHistorialDto(
            a.Id,
            "Abono",
            a.FechaAbono,
            a.MontoTotal,
            null,
            null,
            a.MetodoPago,
            a.ModoAplicacion,
            a.Nota,
            a.Anulado,
            a.MotivoAnulacion,
            a.Aplicaciones
                .OrderBy(ap => ap.Consumo.FechaConsumo)
                .Select(ap => new DetalleAplicacionDto(
                    ap.ConsumoId,
                    ap.Consumo.FechaConsumo,
                    ap.Consumo.Nota,
                    ap.MontoAplicado))
                .ToList()));

        var historial = movimientosConsumos
            .Concat(movimientosAbonos)
            .OrderByDescending(m => m.Fecha)
            .ThenBy(m => m.Tipo == "Abono" ? 0 : 1)
            .ToList();

        return new ClienteDetalleDto(
            cliente.Id,
            cliente.NombreCompleto,
            cliente.Telefono,
            cliente.Notas,
            cliente.Activo,
            cliente.FechaCreacion,
            saldo,
            estado,
            diasAtraso,
            deudasActivas,
            historial);
    }

    public async Task<Guid> CrearAsync(
        CrearClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var nombre = ValidarNombre(request.NombreCompleto);
        var telefono = LimpiarOpcional(request.Telefono, 25, "El teléfono");
        var notas = LimpiarOpcional(request.Notas, 500, "Las notas");

        var cliente = new Cliente
        {
            Id = Guid.NewGuid(),
            NombreCompleto = nombre,
            Telefono = telefono,
            Notas = notas,
            Activo = true,
            FechaCreacion = _reloj.AhoraUtc
        };

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync(cancellationToken);

        return cliente.Id;
    }

    public async Task ActualizarAsync(
        ActualizarClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _context.Clientes
            .Include(c => c.Consumos)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (cliente is null)
        {
            throw new ReglaNegocioException("El cliente especificado no existe.");
        }

        var nombre = ValidarNombre(request.NombreCompleto);
        var telefono = LimpiarOpcional(request.Telefono, 25, "El teléfono");
        var notas = LimpiarOpcional(request.Notas, 500, "Las notas");

        if (!request.Activo && cliente.Consumos.Any(c => !c.Anulado && c.SaldoPendiente > 0m))
        {
            throw new ReglaNegocioException("No se puede desactivar un cliente mientras tenga saldo pendiente.");
        }

        cliente.NombreCompleto = nombre;
        cliente.Telefono = telefono;
        cliente.Notas = notas;
        cliente.Activo = request.Activo;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DesactivarAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _context.Clientes
            .Include(c => c.Consumos)
            .FirstOrDefaultAsync(c => c.Id == clienteId, cancellationToken);

        if (cliente is null)
        {
            throw new ReglaNegocioException("El cliente especificado no existe.");
        }

        if (cliente.Consumos.Any(c => !c.Anulado && c.SaldoPendiente > 0m))
        {
            throw new ReglaNegocioException("No se puede desactivar un cliente con deudas pendientes.");
        }

        cliente.Activo = false;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string ValidarNombre(string? nombre)
    {
        var limpio = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(limpio))
        {
            throw new ReglaNegocioException("El nombre completo del cliente es obligatorio.");
        }

        if (limpio.Length > 150)
        {
            throw new ReglaNegocioException("El nombre completo no puede superar los 150 caracteres.");
        }

        return limpio;
    }

    private static string? LimpiarOpcional(string? valor, int longitudMaxima, string etiquetaCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var limpio = valor.Trim();
        if (limpio.Length > longitudMaxima)
        {
            throw new ReglaNegocioException($"{etiquetaCampo} no puede superar los {longitudMaxima} caracteres.");
        }

        return limpio;
    }
}
