using MercadoPagoTracker.Domain.ValueObjects;

namespace MercadoPagoTracker.Domain.Exceptions;

/// <summary>
/// Se lanza cuando se intenta una transición de estado no permitida
/// sobre una Transaccion (ej. revertir algo que no estaba Approved).
/// </summary>
public sealed class TransicionInvalidaException : Exception
{
    public EstadoTransaccion EstadoActual { get; }
    public EstadoTransaccion EstadoDestino { get; }

    public TransicionInvalidaException(EstadoTransaccion estadoActual, EstadoTransaccion estadoDestino)
        : base($"No se puede transicionar de '{estadoActual}' a '{estadoDestino}'.")
    {
        EstadoActual = estadoActual;
        EstadoDestino = estadoDestino;
    }
}
