using MercadoPagoTracker.Application.Ports;
using Microsoft.AspNetCore.DataProtection;

namespace MercadoPagoTracker.Infrastructure.Security;

/// <summary>
/// Encripta el Access Token de Mercado Pago antes de guardarlo en Postgres,
/// usando Data Protection API (built-in en ASP.NET Core, sin librerías extra).
/// El "purpose" string actúa como contexto de encriptación: si cambia,
/// los datos protegidos con el purpose anterior dejan de poder desencriptarse,
/// así que no debe modificarse una vez en producción.
/// </summary>
public class TokenProtector : ITokenProtector
{
    private readonly IDataProtector _protector;

    public TokenProtector(IDataProtectionProvider provider)
        => _protector = provider.CreateProtector("MercadoPagoTracker.MercadoPago.AccessToken.v1");

    public string Protect(string plainText) => _protector.Protect(plainText);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}
