using MercadoPagoTracker.Domain.Common;
using MercadoPagoTracker.Domain.Events;
using MercadoPagoTracker.Domain.Exceptions;
using MercadoPagoTracker.Domain.ValueObjects;

namespace MercadoPagoTracker.Domain.Aggregates;

/// <summary>
/// Aggregate Root central del dominio: representa una transacción de ingreso
/// proveniente de Mercado Pago.
///
/// Reglas de negocio:
/// - Se crea siempre en estado Approved (es el único estado de entrada al sistema;
///   estados como pending/rejected/in_process no generan una Transaccion).
/// - Solo puede transicionar de Approved hacia Refunded o ChargedBack.
/// - Cada transición dispara el Domain Event correspondiente, que es lo único
///   que conecta este Aggregate con el resto del sistema (subtotal, SignalR).
/// </summary>
public class Transaccion : AggregateRoot
{
    public Guid CuentaMercadoPagoId { get; private set; }
    public MercadoPagoPaymentId MpPaymentId { get; private set; } = null!;
    public Dinero Monto { get; private set; } = null!;
    public EstadoTransaccion Estado { get; private set; }
    public DateTime CreadoEn { get; private set; }
    public DateTime? ActualizadoEn { get; private set; }

    private Transaccion() { } // EF Core

    /// <summary>
    /// Único punto de entrada para crear una Transaccion. Siempre nace Approved.
    /// </summary>
    public static Transaccion CrearAprobada(Guid cuentaMercadoPagoId, MercadoPagoPaymentId mpPaymentId, Dinero monto)
    {
        var transaccion = new Transaccion
        {
            CuentaMercadoPagoId = cuentaMercadoPagoId,
            MpPaymentId = mpPaymentId,
            Monto = monto,
            Estado = EstadoTransaccion.Approved,
            CreadoEn = DateTime.UtcNow
        };

        transaccion.AddDomainEvent(new TransaccionAprobadaEvent(transaccion.Id, mpPaymentId, monto));
        return transaccion;
    }

    /// <summary>
    /// Revierte una transacción Approved hacia Refunded o ChargedBack.
    /// Es idempotente a nivel de aplicación: si ya está en el estado destino,
    /// no hace nada ni dispara el evento de nuevo (ver guarda interna).
    /// </summary>
    public void Revertir(EstadoTransaccion nuevoEstado)
    {
        if (nuevoEstado is not (EstadoTransaccion.Refunded or EstadoTransaccion.ChargedBack))
            throw new ArgumentException("Revertir solo admite Refunded o ChargedBack.", nameof(nuevoEstado));

        // Idempotencia a nivel de aplicación: si ya estaba en ese estado, no repetir el efecto.
        if (Estado == nuevoEstado) return;

        if (Estado != EstadoTransaccion.Approved)
            throw new TransicionInvalidaException(Estado, nuevoEstado);

        Estado = nuevoEstado;
        ActualizadoEn = DateTime.UtcNow;

        AddDomainEvent(new TransaccionRevertidaEvent(Id, MpPaymentId, Monto, nuevoEstado));
    }

    /// <summary>
    /// Indica si esta transacción debe sumar (true) o restar (false) al subtotal.
    /// Solo Approved suma; Refunded y ChargedBack restan el mismo monto original.
    /// </summary>
    public bool SumaAlSubtotal => Estado == EstadoTransaccion.Approved;
}
