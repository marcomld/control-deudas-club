using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class LogAuditoriaConfiguration : IEntityTypeConfiguration<LogAuditoria>
{
    public void Configure(EntityTypeBuilder<LogAuditoria> builder)
    {
        builder.ToTable("LogsAuditoria");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Entidad)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.EntidadId)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(l => l.Accion)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(l => l.DetalleJson)
            .IsRequired();

        builder.Property(l => l.FechaUtc)
            .IsRequired();

        builder.HasIndex(l => l.FechaUtc);
        builder.HasIndex(l => new { l.Entidad, l.EntidadId });
    }
}
