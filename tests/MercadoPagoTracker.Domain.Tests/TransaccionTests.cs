using MercadoPagoTracker.Domain.Aggregates;
using MercadoPagoTracker.Domain.Events;
using MercadoPagoTracker.Domain.Exceptions;
using MercadoPagoTracker.Domain.ValueObjects;
using Xunit;

namespace MercadoPagoTracker.Domain.Tests;

public class TransaccionTests
{
    private static Transaccion CrearTransaccionAprobada(decimal monto = 100m)
        => Transaccion.CrearAprobada(
            Guid.NewGuid(),
            new MercadoPagoPaymentId("12345"),
            new Dinero(monto, "ARS"));

    [Fact]
    public void CrearAprobada_DeberiaQuedarEnEstadoApproved()
    {
        var transaccion = CrearTransaccionAprobada();

        Assert.Equal(EstadoTransaccion.Approved, transaccion.Estado);
        Assert.True(transaccion.SumaAlSubtotal);
    }

    [Fact]
    public void CrearAprobada_DeberiaDispararTransaccionAprobadaEvent()
    {
        var transaccion = CrearTransaccionAprobada(250m);

        var evento = Assert.Single(transaccion.DomainEvents);
        var aprobadaEvent = Assert.IsType<TransaccionAprobadaEvent>(evento);
        Assert.Equal(250m, aprobadaEvent.Monto.Cantidad);
    }

    [Fact]
    public void Revertir_DesdeApprovedARefunded_DeberiaCambiarEstadoYDispararEvento()
    {
        var transaccion = CrearTransaccionAprobada();
        transaccion.ClearDomainEvents(); // simulamos que ya se publicó el evento de creación

        transaccion.Revertir(EstadoTransaccion.Refunded);

        Assert.Equal(EstadoTransaccion.Refunded, transaccion.Estado);
        Assert.False(transaccion.SumaAlSubtotal);

        var evento = Assert.Single(transaccion.DomainEvents);
        Assert.IsType<TransaccionRevertidaEvent>(evento);
    }

    [Fact]
    public void Revertir_DosVecesAlMismoEstado_DeberiaSerIdempotenteYNoDispararEventoDeNuevo()
    {
        var transaccion = CrearTransaccionAprobada();
        transaccion.Revertir(EstadoTransaccion.ChargedBack);
        transaccion.ClearDomainEvents();

        // Segunda notificación del mismo cambio de estado (ej. reintento de webhook de MP)
        transaccion.Revertir(EstadoTransaccion.ChargedBack);

        Assert.Empty(transaccion.DomainEvents); // no debe volver a disparar el evento
        Assert.Equal(EstadoTransaccion.ChargedBack, transaccion.Estado);
    }

    [Fact]
    public void Revertir_DesdeUnEstadoYaRevertido_DeberiaLanzarExcepcion()
    {
        var transaccion = CrearTransaccionAprobada();
        transaccion.Revertir(EstadoTransaccion.Refunded);

        // Una vez Refunded, no puede pasar a ChargedBack (no estaba Approved)
        Assert.Throws<TransicionInvalidaException>(() => transaccion.Revertir(EstadoTransaccion.ChargedBack));
    }
}
