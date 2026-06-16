namespace MercadoPagoTracker.Application.Dtos;

/// <summary>
/// DTO de salida para consultas de subtotal. Se serializa tal cual hacia
/// la API REST y hacia el payload del evento de SignalR.
/// </summary>
public sealed record SubtotalDto(
    decimal Total,
    string Moneda,
    DateOnly Desde,
    DateOnly Hasta,
    int CantidadTransacciones);

/// <summary>
/// DTO de salida que representa una Transaccion ya mapeada para el front,
/// sin exponer detalles internos del Aggregate.
/// </summary>
public sealed record TransaccionDto(
    Guid Id,
    string MpPaymentId,
    decimal Monto,
    string Moneda,
    string Estado,
    DateTime CreadoEn);

/// <summary>
/// Respuesta cruda esperada desde la API de Mercado Pago al consultar un pago.
/// Mapea solo los campos que el dominio necesita, no el payload completo de MP.
/// </summary>
public sealed record MpPaymentResponse(
    string Id,
    string Status, // approved | refunded | charged_back | pending | rejected | in_process | cancelled
    decimal TransactionAmount,
    string CurrencyId);
