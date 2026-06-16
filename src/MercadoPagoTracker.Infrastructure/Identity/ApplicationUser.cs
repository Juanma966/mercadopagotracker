using Microsoft.AspNetCore.Identity;

namespace MercadoPagoTracker.Infrastructure.Identity;

/// <summary>
/// Usuario de autenticación. Vive en Infrastructure porque "quién puede
/// loguearse" es un detalle de seguridad/infraestructura, no un concepto
/// del dominio de negocio (Transaccion, CuentaMercadoPago).
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string NombreCompleto { get; set; } = string.Empty;
}
