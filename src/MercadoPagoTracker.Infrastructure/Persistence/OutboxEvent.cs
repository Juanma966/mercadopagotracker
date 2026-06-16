namespace MercadoPagoTracker.Infrastructure.Persistence;

/// <summary>
/// Entidad técnica (no de dominio) que representa un evento webhook recibido
/// de Mercado Pago, pendiente de ser procesado de forma resiliente.
///
/// El endpoint del webhook SOLO inserta una fila aquí y responde 200 OK.
/// Todo el procesamiento real ocurre después, vía OutboxProcessorService.
/// </summary>
public class OutboxEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string MpPaymentId { get; set; } = string.Empty;
    public string PayloadCrudo { get; set; } = string.Empty; // JSON original de la notificación, por trazabilidad
    public OutboxEstado Estado { get; set; } = OutboxEstado.Pending;
    public int RetryCount { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public string? UltimoError { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime? ProcesadoEn { get; set; }
}

public enum OutboxEstado
{
    Pending,
    Processing,
    Processed,
    Failed
}
