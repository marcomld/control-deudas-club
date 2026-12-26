using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Clientes");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.NombreCompleto)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Telefono)
            .HasMaxLength(25);

        builder.Property(c => c.Notas)
            .HasMaxLength(500);

        builder.Property(c => c.Activo)
            .HasDefaultValue(true);

        builder.Property(c => c.FechaCreacion)
            .IsRequired();

        builder.HasIndex(c => c.NombreCompleto);
        builder.HasIndex(c => c.Activo);
    }
}
