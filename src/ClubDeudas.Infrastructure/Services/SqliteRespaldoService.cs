using System.Text;
using ClubDeudas.Application.Common.Interfaces;
using ClubDeudas.Application.DTOs;
using ClubDeudas.Application.Interfaces;
using ClubDeudas.Domain.Exceptions;
using ClubDeudas.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClubDeudas.Infrastructure.Services;

public sealed record SqliteStorageOptions(string ConnectionString);

/// <summary>
/// Servicio de respaldo y restauración segura para bases de datos SQLite locales.
/// </summary>
public class SqliteRespaldoService : IRespaldoService
{
    private static readonly byte[] SqliteHeaderMagic = Encoding.ASCII.GetBytes("SQLite format 3\0");
    private static readonly string[] TablasRequeridas =
    [
        "Clientes",
        "Consumos",
        "Abonos",
        "AplicacionesAbono",
        "ConfiguracionesSistema",
        "LogsAuditoria"
    ];

    private readonly SqliteStorageOptions _options;
    private readonly IRelojSistema _reloj;

    public SqliteRespaldoService(SqliteStorageOptions options, IRelojSistema reloj)
    {
        _options = options;
        _reloj = reloj;
    }

    public async Task<ArchivoExportadoDto> ExportarBaseDatosAsync(CancellationToken cancellationToken = default)
    {
        var rutaOrigen = ObtenerRutaArchivoDb();
        if (!File.Exists(rutaOrigen))
        {
            throw new ReglaNegocioException("No se encontró el archivo de base de datos local para respaldar.");
        }

        var rutaTemp = Path.Combine(Path.GetTempPath(), $"clubdeudas_backup_{Guid.NewGuid():N}.db");

        try
        {
            await using (var origen = new SqliteConnection(_options.ConnectionString))
            await using (var destino = new SqliteConnection($"Data Source={rutaTemp};Pooling=False"))
            {
                await origen.OpenAsync(cancellationToken);
                await destino.OpenAsync(cancellationToken);
                origen.BackupDatabase(destino);
            }

            var bytes = await File.ReadAllBytesAsync(rutaTemp, cancellationToken);
            var nombre = $"clubdeudas_respaldo_{_reloj.AhoraUtc:yyyyMMdd_HHmmss}.db";
            return new ArchivoExportadoDto(nombre, "application/octet-stream", bytes);
        }
        finally
        {
            EliminarArchivoSilencioso(rutaTemp);
        }
    }

    public async Task RestaurarBaseDatosAsync(byte[] contenidoDb, CancellationToken cancellationToken = default)
    {
        if (contenidoDb is null || contenidoDb.Length < SqliteHeaderMagic.Length)
        {
            throw new ReglaNegocioException("El archivo seleccionado está vacío o no es un respaldo SQLite válido.");
        }

        if (!contenidoDb.AsSpan(0, SqliteHeaderMagic.Length).SequenceEqual(SqliteHeaderMagic))
        {
            throw new ReglaNegocioException("El archivo seleccionado no tiene un encabezado SQLite 3 válido.");
        }

        var rutaDestino = ObtenerRutaArchivoDb();
        var rutaStaging = Path.Combine(Path.GetTempPath(), $"clubdeudas_restore_{Guid.NewGuid():N}.db");
        var rutaSeguridad = $"{rutaDestino}.bak";

        try
        {
            await File.WriteAllBytesAsync(rutaStaging, contenidoDb, cancellationToken);

            // Validar integridad física y estructura mínima de tablas del respaldo antes de tocar la BD viva
            await ValidarRespaldoSqliteAsync(rutaStaging, cancellationToken);

            SqliteConnection.ClearAllPools();

            var directorioDestino = Path.GetDirectoryName(rutaDestino);
            if (!string.IsNullOrWhiteSpace(directorioDestino))
            {
                Directory.CreateDirectory(directorioDestino);
            }

            if (File.Exists(rutaDestino))
            {
                File.Copy(rutaDestino, rutaSeguridad, overwrite: true);
            }

            EliminarArchivoSilencioso($"{rutaDestino}-wal");
            EliminarArchivoSilencioso($"{rutaDestino}-shm");

            File.Copy(rutaStaging, rutaDestino, overwrite: true);

            // Asegurar migraciones al día en caso de restaurar un respaldo de versión anterior
            var dbOptions = new DbContextOptionsBuilder<ClubDeudasDbContext>()
                .UseSqlite(_options.ConnectionString)
                .Options;

            await using var verifyContext = new ClubDeudasDbContext(dbOptions, _reloj);
            await verifyContext.Database.MigrateAsync(cancellationToken);
        }
        catch (ReglaNegocioException)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (File.Exists(rutaSeguridad))
            {
                SqliteConnection.ClearAllPools();
                File.Copy(rutaSeguridad, rutaDestino, overwrite: true);
            }
            throw new ReglaNegocioException($"No se pudo restaurar el respaldo: {ex.Message}", ex);
        }
        finally
        {
            EliminarArchivoSilencioso(rutaStaging);
        }
    }

    private string ObtenerRutaArchivoDb()
    {
        var builder = new SqliteConnectionStringBuilder(_options.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource) || builder.DataSource == ":memory:")
        {
            throw new ReglaNegocioException("El respaldo y restauración solo está disponible para bases de datos SQLite almacenadas en archivo.");
        }

        return Path.GetFullPath(builder.DataSource);
    }

    private static async Task ValidarRespaldoSqliteAsync(string rutaArchivo, CancellationToken cancellationToken)
    {
        await using var conn = new SqliteConnection($"Data Source={rutaArchivo};Mode=ReadOnly;Pooling=False");
        await conn.OpenAsync(cancellationToken);

        await using (var cmdIntegridad = conn.CreateCommand())
        {
            cmdIntegridad.CommandText = "PRAGMA integrity_check;";
            var resultado = (await cmdIntegridad.ExecuteScalarAsync(cancellationToken))?.ToString();
            if (!string.Equals(resultado, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new ReglaNegocioException("El archivo de respaldo está corrupto y no superó la verificación de integridad de SQLite.");
            }
        }

        var tablasPresentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmdTablas = conn.CreateCommand())
        {
            cmdTablas.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";
            await using var reader = await cmdTablas.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                tablasPresentes.Add(reader.GetString(0));
            }
        }

        var faltantes = TablasRequeridas.Where(t => !tablasPresentes.Contains(t)).ToList();
        if (faltantes.Count > 0)
        {
            throw new ReglaNegocioException(
                $"El respaldo no pertenece al sistema Control de Deudas (faltan tablas: {string.Join(", ", faltantes)}).");
        }
    }

    private static void EliminarArchivoSilencioso(string ruta)
    {
        try
        {
            if (File.Exists(ruta))
            {
                File.Delete(ruta);
            }
        }
        catch
        {
            // Ignorar limpieza temporal no crítica
        }
    }
}
