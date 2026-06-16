namespace MercadoPagoTracker.Infrastructure.MercadoPago;

/// <summary>
/// Configuración de acceso a la API de Mercado Pago.
/// BaseUrl es lo único realmente "global"; el AccessToken real de cada
/// cliente vive en CuentaMercadoPago, no aquí.
/// </summary>
public class MercadoPagoOptions
{
    public const string SectionName = "MercadoPago";

    public string BaseUrl { get; set; } = "https://api.mercadopago.com";
}
