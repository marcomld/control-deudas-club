using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class AbonoConfiguration : IEntityTypeConfiguration<Abono>
{
    public void Configure(EntityTypeBuilder<Abono> builder)
    {
        builder.ToTable("Abonos");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.FechaAbono)
            .IsRequired();

        builder.Property(a => a.MontoTotal)
            .HasColumnType("decimal(18,2)")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(a => a.MetodoPago)
            .IsRequired();

        builder.Property(a => a.ModoAplicacion)
            .IsRequired();

        builder.Property(a => a.Nota)
            .HasMaxLength(500);

        builder.Property(a => a.Anulado)
            .HasDefaultValue(false);

        builder.Property(a => a.MotivoAnulacion)
            .HasMaxLength(300);

        builder.HasOne(a => a.Cliente)
            .WithMany(cl => cl.Abonos)
            .HasForeignKey(a => a.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.ClienteId);
        builder.HasIndex(a => a.FechaAbono);
        builder.HasIndex(a => new { a.ClienteId, a.Anulado, a.FechaAbono });
    }
}
