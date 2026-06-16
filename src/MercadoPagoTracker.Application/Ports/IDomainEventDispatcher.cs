using MercadoPagoTracker.Domain.Common;

namespace MercadoPagoTracker.Application.Ports;

/// <summary>
/// Puerto de aplicación encargado de despachar los eventos generados por el dominio.
/// </summary>
public interface IDomainEventDispatcher
{
    /// <summary>
    /// Toma una colección de eventos de dominio y los procesa (ej. los guarda en el Outbox o los publica).
    /// </summary>
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}