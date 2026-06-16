using MercadoPagoTracker.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MercadoPagoTracker.Infrastructure.Persistence.Configurations;

public class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("transacciones");

        builder.HasKey(t => t.Id);

        builder.OwnsOne(t => t.Monto, m =>
        {
            m.Property(p => p.Cantidad)
                .HasColumnName("monto")
                .HasColumnType("numeric(18,2)")
                .IsRequired();

            m.Property(p => p.Moneda)
                .HasColumnName("moneda")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.Property(t => t.MpPaymentId)
            .HasConversion(
                id => id.Value,
                value => new Domain.ValueObjects.MercadoPagoPaymentId(value))
            .HasColumnName("mp_payment_id")
            .HasMaxLength(100)
            .IsRequired();

        // Garantiza idempotencia a nivel de base de datos (RNF08):
        // no pueden existir dos Transacciones para el mismo pago de MP.
        builder.HasIndex(t => t.MpPaymentId).IsUnique();

        builder.Property(t => t.Estado)
            .HasConversion<string>()
            .HasColumnName("estado")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(t => t.CuentaMercadoPagoId)
            .HasColumnName("cuenta_mercado_pago_id")
            .IsRequired();

        builder.Property(t => t.CreadoEn).HasColumnName("creado_en");
        builder.Property(t => t.ActualizadoEn).HasColumnName("actualizado_en");

        // Los Domain Events son transitorios, nunca se persisten.
        builder.Ignore(t => t.DomainEvents);

        builder.HasIndex(t => t.CreadoEn); // acelera filtros por rango de fechas
    }
}
