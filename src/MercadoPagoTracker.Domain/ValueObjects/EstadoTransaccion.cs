namespace MercadoPagoTracker.Domain.ValueObjects;

/// <summary>
/// Estados relevantes del ciclo de vida de una transacción para el negocio.
/// Se persiste como string en BD (no como int) para legibilidad directa en Postgres.
/// </summary>
public enum EstadoTransaccion
{
    Approved,
    Refunded,
    ChargedBack
}
