using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MercadoPagoTracker.Infrastructure.Realtime;

/// <summary>
/// Hub intencionalmente vacío. El front nunca invoca métodos sobre este hub;
/// solo se conecta para recibir el evento "SubtotalActualizado" que el
/// servidor empuja desde SignalRNotifier. Mantenerlo vacío es la simplificación
/// elegida para el MVP: sin Groups, sin métodos custom, sin estado por conexión.
/// </summary>
[Authorize]
public class IncomeHub : Hub
{
}
