using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;

namespace MercadoPagoTracker.Application.Services;

/// <summary>
/// Lado de lectura (Query) del subtotal de ingresos. Separado de
/// PaymentNotificationProcessor para mantener la distinción CQRS
/// (comandos que mutan vs. consultas que solo leen), aunque ya no
/// pase por MediatR en este MVP.
/// </summary>
public class IncomeQueryService
{
    private readonly ITransaccionRepository _transaccionRepository;

    public IncomeQueryService(ITransaccionRepository transaccionRepository)
    {
        _transaccionRepository = transaccionRepository;
    }

    public Task<SubtotalDto> GetSubtotalAsync(DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (hasta < desde)
            throw new ArgumentException("La fecha 'hasta' no puede ser anterior a 'desde'.");

        return _transaccionRepository.GetSubtotalAsync(desde, hasta, ct);
    }
}
