using ClubDeudas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClubDeudas.Infrastructure.Persistence.Configurations;

public class ConfiguracionSistemaConfiguration : IEntityTypeConfiguration<ConfiguracionSistema>
{
    public void Configure(EntityTypeBuilder<ConfiguracionSistema> builder)
    {
        builder.ToTable("ConfiguracionesSistema");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.NombreClub)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(c => c.DiasUmbralMora)
            .IsRequired()
            .HasDefaultValue(7);

        builder.Property(c => c.MonedaSimbolo)
            .IsRequired()
            .HasMaxLength(5)
            .HasDefaultValue("$");

        builder.HasData(new ConfiguracionSistema
        {
            Id = 1,
            NombreClub = "Club de Nutrición",
            DiasUmbralMora = 7,
            MonedaSimbolo = "$"
        });
    }
}
