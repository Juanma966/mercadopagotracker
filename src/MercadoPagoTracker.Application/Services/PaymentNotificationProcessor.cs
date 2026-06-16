using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Domain.Aggregates;
using MercadoPagoTracker.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace MercadoPagoTracker.Application.Services;

/// <summary>
/// Caso de uso principal: dado el ID de un pago de MP, consulta su estado real
/// contra la API y aplica la transición correspondiente sobre el Aggregate.
///
/// Es llamado por el OutboxProcessorService (Infrastructure) en background,
/// nunca directamente desde el endpoint del webhook (eso solo guarda en Outbox).
///
/// Reemplaza lo que en el diseño original era un Command + Handler de MediatR;
/// se simplificó a una clase de servicio común para reducir superficie en el MVP.
///
/// Nota de diseño: este servicio NO notifica por SignalR directamente. La
/// notificación ocurre en el AppDbContext tras SaveChangesAsync, a través del
/// IDomainEventDispatcher, que es quien reacciona a los Domain Events
/// acumulados por el Aggregate. Esto evita notificar dos veces por la misma
/// operación y mantiene la regla "el dominio decide qué pasó, no el caso de uso".
/// </summary>
public class PaymentNotificationProcessor
{
    private readonly IMercadoPagoClient _mpClient;
    private readonly ITransaccionRepository _transaccionRepository;
    private readonly ICuentaMercadoPagoRepository _cuentaRepository;
    private readonly ITokenProtector _tokenProtector;
    private readonly ILogger<PaymentNotificationProcessor> _logger;

    public PaymentNotificationProcessor(
        IMercadoPagoClient mpClient,
        ITransaccionRepository transaccionRepository,
        ICuentaMercadoPagoRepository cuentaRepository,
        ITokenProtector tokenProtector,
        ILogger<PaymentNotificationProcessor> logger)
    {
        _mpClient = mpClient;
        _transaccionRepository = transaccionRepository;
        _cuentaRepository = cuentaRepository;
        _tokenProtector = tokenProtector;
        _logger = logger;
    }

    public async Task ProcessAsync(string mpPaymentId, CancellationToken ct)
    {
        var cuenta = await _cuentaRepository.GetUnicaCuentaActivaAsync(ct);
        if (cuenta is null)
        {
            _logger.LogError("No hay ninguna CuentaMercadoPago activa configurada. No se puede procesar el pago {MpPaymentId}.", mpPaymentId);
            throw new InvalidOperationException("No hay cuenta de Mercado Pago activa configurada.");
        }

        var accessToken = _tokenProtector.Unprotect(cuenta.AccessTokenProtegido);
        var pago = await _mpClient.GetPaymentAsync(accessToken, mpPaymentId, ct);

        var existente = await _transaccionRepository.FindByMpPaymentIdAsync(mpPaymentId, ct);

        if (existente is null)
        {
            if (pago.Status != "approved")
            {
                // Estados como pending/rejected/in_process no generan transacción.
                // Se registra en log para trazabilidad pero no afecta el subtotal.
                _logger.LogInformation("Pago {MpPaymentId} con estado '{Estado}' ignorado (no es approved).", mpPaymentId, pago.Status);
                return;
            }

            var transaccion = Transaccion.CrearAprobada(
                cuenta.Id,
                new MercadoPagoPaymentId(pago.Id),
                new Dinero(pago.TransactionAmount, pago.CurrencyId));

            await _transaccionRepository.AddAsync(transaccion, ct);
        }
        else
        {
            if (pago.Status is "refunded" or "charged_back")
            {
                var nuevoEstado = pago.Status == "refunded" ? EstadoTransaccion.Refunded : EstadoTransaccion.ChargedBack;
                existente.Revertir(nuevoEstado);
            }
            else
            {
                _logger.LogInformation("Pago {MpPaymentId} ya existente, estado '{Estado}' no requiere acción.", mpPaymentId, pago.Status);
                return;
            }
        }

        // SaveChangesAsync dispara los Domain Events acumulados por el Aggregate.
        // El AppDbContext (Infrastructure) los publica vía IDomainEventDispatcher,
        // que a su vez notifica por SignalR. Este servicio no necesita saber de eso.
        await _transaccionRepository.SaveChangesAsync(ct);
    }
}
