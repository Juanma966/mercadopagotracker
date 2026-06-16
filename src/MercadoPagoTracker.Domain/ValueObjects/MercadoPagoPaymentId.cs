using MercadoPagoTracker.Domain.Common;

namespace MercadoPagoTracker.Domain.ValueObjects;

/// <summary>
/// Identificador de pago en Mercado Pago. Es un string en la API de MP,
/// pero lo modelamos como Value Object para no pasar "strings pelados"
/// por todo el dominio y dejar clara su intención.
/// </summary>
public sealed class MercadoPagoPaymentId : ValueObject
{
    public string Value { get; }

    private MercadoPagoPaymentId() { Value = string.Empty; } // EF Core

    public MercadoPagoPaymentId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("El ID de pago de Mercado Pago no puede estar vacío.", nameof(value));

        Value = value;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
