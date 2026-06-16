using MercadoPagoTracker.Domain.Common;
using MercadoPagoTracker.Domain.ValueObjects;

namespace MercadoPagoTracker.Domain.Events;

/// <summary>
/// Se dispara cuando una transacción nueva se registra como aprobada (acreditada).
/// Suma al subtotal de ingresos.
/// </summary>
public sealed class TransaccionAprobadaEvent : IDomainEvent
{
    public Guid TransaccionId { get; }
    public MercadoPagoPaymentId MpPaymentId { get; }
    public Dinero Monto { get; }
    public DateTime OcurridoEn { get; }

    public TransaccionAprobadaEvent(Guid transaccionId, MercadoPagoPaymentId mpPaymentId, Dinero monto)
    {
        TransaccionId = transaccionId;
        MpPaymentId = mpPaymentId;
        Monto = monto;
        OcurridoEn = DateTime.UtcNow;
    }
}

/// <summary>
/// Se dispara cuando una transacción previamente aprobada se revierte
/// (refunded o charged_back). Resta del subtotal de ingresos.
/// </summary>
public sealed class TransaccionRevertidaEvent : IDomainEvent
{
    public Guid TransaccionId { get; }
    public MercadoPagoPaymentId MpPaymentId { get; }
    public Dinero Monto { get; }
    public EstadoTransaccion NuevoEstado { get; }
    public DateTime OcurridoEn { get; }

    public TransaccionRevertidaEvent(Guid transaccionId, MercadoPagoPaymentId mpPaymentId, Dinero monto, EstadoTransaccion nuevoEstado)
    {
        TransaccionId = transaccionId;
        MpPaymentId = mpPaymentId;
        Monto = monto;
        NuevoEstado = nuevoEstado;
        OcurridoEn = DateTime.UtcNow;
    }
}
