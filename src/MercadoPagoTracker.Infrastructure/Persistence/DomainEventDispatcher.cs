using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Domain.Common;
using MercadoPagoTracker.Domain.Events;
using Microsoft.Extensions.Logging;

namespace MercadoPagoTracker.Infrastructure.Persistence;

/// <summary>
/// Implementación del dispatcher: procesa lotes de eventos de dominio,
/// recalcula el subtotal de "hoy" de manera eficiente y lo empuja por SignalR.
/// </summary>
public class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly ITransaccionRepository _transaccionRepository;
    private readonly IRealtimeNotifier _notifier;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(
        ITransaccionRepository transaccionRepository,
        IRealtimeNotifier notifier,
        ILogger<DomainEventDispatcher> logger)
    {
        _transaccionRepository = transaccionRepository;
        _notifier = notifier;
        _logger = logger;
    }

    // EDICIÓN: Ahora implementa la firma correcta recibiendo el lote (IEnumerable)
    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        if (domainEvents == null || !domainEvents.Any())
            return;

        bool requiereNotificacion = false;

        foreach (var domainEvent in domainEvents)
        {
            switch (domainEvent)
            {
                case TransaccionAprobadaEvent aprobada:
                    _logger.LogInformation("Transaccion {Id} aprobada por {Monto}.", aprobada.TransaccionId, aprobada.Monto);
                    requiereNotificacion = true;
                    break;

                case TransaccionRevertidaEvent revertida:
                    _logger.LogInformation("Transaccion {Id} revertida a {Estado}.", revertida.TransaccionId, revertida.NuevoEstado);
                    requiereNotificacion = true;
                    break;

                default:
                    _logger.LogWarning("Domain event sin handler registrado: {Tipo}", domainEvent.GetType().Name);
                    break;
            }
        }

        // OPTIMIZACIÓN: Si hubo eventos válidos, ejecutamos la consulta y el push por SignalR UNA sola vez por lote.
        if (requiereNotificacion)
        {
            await NotificarSubtotalActualAsync(cancellationToken);
        }
    }

    private async Task NotificarSubtotalActualAsync(CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        SubtotalDto subtotal = await _transaccionRepository.GetSubtotalAsync(hoy, hoy, ct);
        await _notifier.NotifySubtotalUpdatedAsync(subtotal, ct);
    }
}