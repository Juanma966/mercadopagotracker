using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;
using Microsoft.AspNetCore.SignalR;

namespace MercadoPagoTracker.Infrastructure.Realtime;

/// <summary>
/// Implementación mínima: un solo evento, a todos los clientes conectados.
/// Con el volumen esperado (un negocio, pocos usuarios viendo el dashboard)
/// no hace falta Groups ni filtrado por usuario/cuenta.
/// </summary>
public class SignalRNotifier : IRealtimeNotifier
{
    private readonly IHubContext<IncomeHub> _hub;

    public SignalRNotifier(IHubContext<IncomeHub> hub) => _hub = hub;

    public Task NotifySubtotalUpdatedAsync(SubtotalDto subtotal, CancellationToken ct)
        => _hub.Clients.All.SendAsync("SubtotalActualizado", subtotal, ct);
}
