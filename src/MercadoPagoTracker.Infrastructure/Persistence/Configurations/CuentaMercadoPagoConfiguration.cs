using MercadoPagoTracker.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MercadoPagoTracker.Infrastructure.Persistence.Configurations;

public class CuentaMercadoPagoConfiguration : IEntityTypeConfiguration<CuentaMercadoPago>
{
    public void Configure(EntityTypeBuilder<CuentaMercadoPago> builder)
    {
        builder.ToTable("cuentas_mercado_pago");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.NombreCliente).HasColumnName("nombre_cliente").HasMaxLength(200).IsRequired();
        builder.Property(c => c.AccessTokenProtegido).HasColumnName("access_token_protegido").IsRequired();
        builder.Property(c => c.WebhookSecret).HasColumnName("webhook_secret").IsRequired();
        builder.Property(c => c.Activa).HasColumnName("activa").IsRequired();
        builder.Property(c => c.CreadoEn).HasColumnName("creado_en");

        builder.Ignore(c => c.DomainEvents);
    }
}
