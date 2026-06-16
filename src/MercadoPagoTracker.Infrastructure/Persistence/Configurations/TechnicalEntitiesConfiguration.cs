using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MercadoPagoTracker.Infrastructure.Persistence.Configurations;

public class OutboxEventConfiguration : IEntityTypeConfiguration<OutboxEvent>
{
    public void Configure(EntityTypeBuilder<OutboxEvent> builder)
    {
        builder.ToTable("outbox_events");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.MpPaymentId).HasColumnName("mp_payment_id").HasMaxLength(100).IsRequired();
        builder.Property(o => o.PayloadCrudo).HasColumnName("payload_crudo").IsRequired();
        builder.Property(o => o.Estado).HasConversion<string>().HasColumnName("estado").HasMaxLength(20).IsRequired();
        builder.Property(o => o.RetryCount).HasColumnName("retry_count");
        builder.Property(o => o.NextRetryAt).HasColumnName("next_retry_at");
        builder.Property(o => o.UltimoError).HasColumnName("ultimo_error");
        builder.Property(o => o.CreadoEn).HasColumnName("creado_en");
        builder.Property(o => o.ProcesadoEn).HasColumnName("procesado_en");

        // El worker filtra constantemente por Estado + NextRetryAt; este índice
        // es el más importante de toda la base para que el polling sea barato.
        builder.HasIndex(o => new { o.Estado, o.NextRetryAt });
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(r => r.Token).HasColumnName("token").IsRequired();
        builder.Property(r => r.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(r => r.RevokedAt).HasColumnName("revoked_at");
        builder.Property(r => r.CreadoEn).HasColumnName("creado_en");

        builder.HasIndex(r => r.Token).IsUnique();
    }
}
