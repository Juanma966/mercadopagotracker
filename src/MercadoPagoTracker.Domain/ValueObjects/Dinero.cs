using MercadoPagoTracker.Domain.Common;

namespace MercadoPagoTracker.Domain.ValueObjects;

/// <summary>
/// Representa un monto de dinero con su moneda. Inmutable.
/// </summary>
public sealed class Dinero : ValueObject
{
    public decimal Cantidad { get; init; } // Cambiado a init para consistencia
    public string Moneda { get; init; } // Solución al error: permite asignación inicial

    // El constructor privado para EF Core ya no necesita ser un bloque vacío
    // .NET 9 maneja excelentemente los constructores sin parámetros para hidratar entidades
    private Dinero()
    {
        Moneda = null!;
    } 

    public Dinero(decimal cantidad, string moneda)
    {
        if (cantidad < 0)
            throw new ArgumentException("El monto no puede ser negativo.", nameof(cantidad));

        if (string.IsNullOrWhiteSpace(moneda) || moneda.Length != 3)
            throw new ArgumentException("La moneda debe ser un código ISO 4217 de 3 letras.", nameof(moneda));

        Cantidad = cantidad;
        Moneda = moneda.ToUpperInvariant();
    }

    public Dinero Sumar(Dinero otro)
    {
        if (otro.Moneda != Moneda)
            throw new InvalidOperationException("No se pueden sumar montos de distinta moneda.");
        return new Dinero(Cantidad + otro.Cantidad, Moneda);
    }

    public Dinero Restar(Dinero otro)
    {
        if (otro.Moneda != Moneda)
            throw new InvalidOperationException("No se pueden restar montos de distinta moneda.");
        return new Dinero(Cantidad - otro.Cantidad, Moneda);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Cantidad;
        yield return Moneda;
    }

    public override string ToString() => $"{Cantidad:N2} {Moneda}";
}