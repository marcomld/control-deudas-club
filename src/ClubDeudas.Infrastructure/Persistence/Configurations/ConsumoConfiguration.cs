using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class ConsumoConfiguration : IEntityTypeConfiguration<Consumo>
{
    public void Configure(EntityTypeBuilder<Consumo> builder)
    {
        builder.ToTable("Consumos");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.FechaConsumo)
            .IsRequired();

        builder.Property(c => c.MontoTotal)
            .HasColumnType("decimal(18,2)")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(c => c.SaldoPendiente)
            .HasColumnType("decimal(18,2)")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(c => c.Estado)
            .IsRequired();

        builder.Property(c => c.Nota)
            .HasMaxLength(500);

        builder.Property(c => c.Anulado)
            .HasDefaultValue(false);

        builder.Property(c => c.MotivoAnulacion)
            .HasMaxLength(300);

        builder.HasOne(c => c.Cliente)
            .WithMany(cl => cl.Consumos)
            .HasForeignKey(c => c.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.ClienteId);
        builder.HasIndex(c => c.FechaConsumo);
        builder.HasIndex(c => new { c.ClienteId, c.Anulado, c.FechaConsumo });
    }
}
