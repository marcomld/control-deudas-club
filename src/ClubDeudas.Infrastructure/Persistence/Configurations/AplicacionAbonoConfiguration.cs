using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class AplicacionAbonoConfiguration : IEntityTypeConfiguration<AplicacionAbono>
{
    public void Configure(EntityTypeBuilder<AplicacionAbono> builder)
    {
        builder.ToTable("AplicacionesAbono");

        builder.HasKey(ap => ap.Id);

        builder.Property(ap => ap.MontoAplicado)
            .HasColumnType("decimal(18,2)")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(ap => ap.FechaAplicacion)
            .IsRequired();

        builder.HasOne(ap => ap.Abono)
            .WithMany(a => a.Aplicaciones)
            .HasForeignKey(ap => ap.AbonoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ap => ap.Consumo)
            .WithMany(c => c.Aplicaciones)
            .HasForeignKey(ap => ap.ConsumoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ap => ap.AbonoId);
        builder.HasIndex(ap => ap.ConsumoId);
        builder.HasIndex(ap => ap.FechaAplicacion);
    }
}
