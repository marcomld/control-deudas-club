using System.Text.Encodings.Web;
using System.Text.Json;
using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ClubDeudas.Infrastructure.Persistence;

/// <summary>
/// Contexto principal de Entity Framework Core con soporte SQLite y auditoría automática.
/// </summary>
public class ClubDeudasDbContext : DbContext, IClubDeudasDbContext
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IRelojSistema? _reloj;

    public ClubDeudasDbContext(
        DbContextOptions<ClubDeudasDbContext> options,
        IRelojSistema? reloj = null)
        : base(options)
    {
        _reloj = reloj;
    }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Consumo> Consumos => Set<Consumo>();
    public DbSet<Abono> Abonos => Set<Abono>();
    public DbSet<AplicacionAbono> AplicacionesAbono => Set<AplicacionAbono>();
    public DbSet<ConfiguracionSistema> ConfiguracionesSistema => Set<ConfiguracionSistema>();
    public DbSet<LogAuditoria> LogsAuditoria => Set<LogAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClubDeudasDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RegistrarAuditoriaAutomatica();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        RegistrarAuditoriaAutomatica();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RegistrarAuditoriaAutomatica()
    {
        ChangeTracker.DetectChanges();

        var fechaUtc = _reloj?.AhoraUtc ?? DateTime.UtcNow;
        var entradasAuditables = ChangeTracker.Entries()
            .Where(e => e.Entity is not LogAuditoria
                && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (entradasAuditables.Count == 0)
        {
            return;
        }

        var registros = new List<LogAuditoria>(entradasAuditables.Count);

        foreach (var entry in entradasAuditables)
        {
            var accion = DeterminarAccion(entry);
            var entidadId = ObtenerEntidadId(entry);
            var detalle = ConstruirDetalleJson(entry);

            registros.Add(new LogAuditoria
            {
                Id = Guid.NewGuid(),
                Entidad = entry.Entity.GetType().Name,
                EntidadId = entidadId,
                Accion = accion,
                DetalleJson = detalle,
                FechaUtc = fechaUtc
            });
        }

        LogsAuditoria.AddRange(registros);
    }

    private static string DeterminarAccion(EntityEntry entry)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar";
        }

        var propiedadAnulado = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Anulado");
        if (propiedadAnulado is not null
            && propiedadAnulado.OriginalValue is false
            && propiedadAnulado.CurrentValue is true)
        {
            return "Anular";
        }

        return "Actualizar";
    }

    private static string ObtenerEntidadId(EntityEntry entry)
    {
        var claves = entry.Properties
            .Where(p => p.Metadata.IsPrimaryKey())
            .Select(p => (entry.State == EntityState.Deleted ? p.OriginalValue : p.CurrentValue)?.ToString() ?? string.Empty)
            .ToArray();

        return string.Join(",", claves);
    }

    private static string ConstruirDetalleJson(EntityEntry entry)
    {
        Dictionary<string, object?>? antes = null;
        Dictionary<string, object?>? despues = null;

        if (entry.State == EntityState.Added)
        {
            despues = entry.Properties.ToDictionary(
                p => p.Metadata.Name,
                p => p.CurrentValue);
        }
        else if (entry.State == EntityState.Deleted)
        {
            antes = entry.Properties.ToDictionary(
                p => p.Metadata.Name,
                p => p.OriginalValue);
        }
        else if (entry.State == EntityState.Modified)
        {
            antes = new Dictionary<string, object?>();
            despues = new Dictionary<string, object?>();

            foreach (var prop in entry.Properties)
            {
                if (prop.IsModified || prop.Metadata.IsPrimaryKey())
                {
                    antes[prop.Metadata.Name] = prop.OriginalValue;
                    despues[prop.Metadata.Name] = prop.CurrentValue;
                }
            }
        }

        return JsonSerializer.Serialize(new { Antes = antes, Despues = despues }, JsonOptions);
    }
}
