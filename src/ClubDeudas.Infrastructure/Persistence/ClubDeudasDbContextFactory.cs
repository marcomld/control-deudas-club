using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClubDeudas.Infrastructure.Persistence;

/// <summary>
/// Fábrica en tiempo de diseño para ejecutar migraciones EF Core con SQLite.
/// </summary>
public class ClubDeudasDbContextFactory : IDesignTimeDbContextFactory<ClubDeudasDbContext>
{
    public ClubDeudasDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ClubDeudasDbContext>();
        optionsBuilder.UseSqlite("Data Source=clubdeudas_design.db");
        return new ClubDeudasDbContext(optionsBuilder.Options);
    }
}
