using MercadoPagoTracker.Domain.Common;

namespace MercadoPagoTracker.Domain.Aggregates;

/// <summary>
/// Representa una cuenta de Mercado Pago vinculada a un cliente.
/// Hoy (MVP) solo existe una fila activa, pero el modelo ya soporta
/// múltiples cuentas para cuando la app se replique a otros clientes.
///
/// El AccessToken se guarda encriptado (ver Infrastructure/Security/TokenProtector);
/// este Aggregate no sabe ni le importa cómo se encripta, solo lo transporta.
/// </summary>
public class CuentaMercadoPago : AggregateRoot
{
    public string NombreCliente { get; private set; } = string.Empty;
    public string AccessTokenProtegido { get; private set; } = string.Empty;
    public string WebhookSecret { get; private set; } = string.Empty;
    public bool Activa { get; private set; }
    public DateTime CreadoEn { get; private set; }

    private CuentaMercadoPago() { } // EF Core

    public static CuentaMercadoPago Crear(string nombreCliente, string accessTokenProtegido, string webhookSecret)
    {
        if (string.IsNullOrWhiteSpace(nombreCliente))
            throw new ArgumentException("El nombre del cliente es obligatorio.", nameof(nombreCliente));

        if (string.IsNullOrWhiteSpace(accessTokenProtegido))
            throw new ArgumentException("El Access Token es obligatorio.", nameof(accessTokenProtegido));

        if (string.IsNullOrWhiteSpace(webhookSecret))
            throw new ArgumentException("El Webhook Secret es obligatorio.", nameof(webhookSecret));

        return new CuentaMercadoPago
        {
            NombreCliente = nombreCliente,
            AccessTokenProtegido = accessTokenProtegido,
            WebhookSecret = webhookSecret,
            Activa = true,
            CreadoEn = DateTime.UtcNow
        };
    }

    public void Desactivar() => Activa = false;

    public void RotarAccessToken(string nuevoAccessTokenProtegido)
    {
        if (string.IsNullOrWhiteSpace(nuevoAccessTokenProtegido))
            throw new ArgumentException("El Access Token no puede estar vacío.", nameof(nuevoAccessTokenProtegido));

        AccessTokenProtegido = nuevoAccessTokenProtegido;
    }
}
