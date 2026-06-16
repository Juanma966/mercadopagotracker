using System.Security.Cryptography;
using System.Text;

namespace MercadoPagoTracker.Infrastructure.MercadoPago;

/// <summary>
/// Valida que una notificación webhook realmente provenga de Mercado Pago,
/// verificando la firma HMAC-SHA256 enviada en el header x-signature.
///
/// Recibe el secret como parámetro (no como configuración fija) porque,
/// a futuro con multi-cliente, cada CuentaMercadoPago tiene su propio secret.
/// </summary>
public class MercadoPagoWebhookSignatureValidator
{
    public bool IsValid(string xSignature, string xRequestId, string dataId, string secret)
    {
        if (string.IsNullOrWhiteSpace(xSignature) || string.IsNullOrWhiteSpace(secret))
            return false;

        var parts = xSignature.Split(',')
            .Select(p => p.Split('=', 2))
            .Where(kv => kv.Length == 2)
            .ToDictionary(kv => kv[0].Trim(), kv => kv[1].Trim());

        if (!parts.TryGetValue("ts", out var ts) || !parts.TryGetValue("v1", out var receivedHash))
            return false;

        var manifest = $"id:{dataId};request-id:{xRequestId};ts:{ts};";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var computedHashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(manifest));
        var computedHash = Convert.ToHexString(computedHashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHash),
            Encoding.UTF8.GetBytes(receivedHash.ToLowerInvariant()));
    }
}
