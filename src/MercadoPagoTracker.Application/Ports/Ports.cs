using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Domain.Aggregates;

namespace MercadoPagoTracker.Application.Ports;

/// <summary>
/// Cliente HTTP hacia la API de Mercado Pago. El AccessToken se pasa como
/// parámetro (no como configuración fija) para soportar múltiples cuentas
/// en el futuro sin cambiar esta interfaz.
/// </summary>
public interface IMercadoPagoClient
{
    Task<MpPaymentResponse> GetPaymentAsync(string accessToken, string mpPaymentId, CancellationToken ct);
}

/// <summary>
/// Repositorio de Transacciones. Encapsula EF Core completamente;
/// Application nunca ve DbContext ni DbSet.
/// </summary>
public interface ITransaccionRepository
{
    Task<Transaccion?> FindByMpPaymentIdAsync(string mpPaymentId, CancellationToken ct);
    Task AddAsync(Transaccion transaccion, CancellationToken ct);
    Task<SubtotalDto> GetSubtotalAsync(DateOnly desde, DateOnly hasta, CancellationToken ct);
    Task<int> SaveChangesAsync(CancellationToken ct);
}

/// <summary>
/// Repositorio de cuentas de Mercado Pago. En el MVP solo se usa
/// "la única cuenta activa"; preparado para multi-cliente a futuro.
/// </summary>
public interface ICuentaMercadoPagoRepository
{
    Task<CuentaMercadoPago?> GetUnicaCuentaActivaAsync(CancellationToken ct);
    Task<CuentaMercadoPago?> GetByIdAsync(Guid id, CancellationToken ct);
}

/// <summary>
/// Notificador de tiempo real. La implementación concreta (SignalR) vive
/// en Infrastructure; Application solo conoce "avisar que el subtotal cambió".
/// </summary>
public interface IRealtimeNotifier
{
    Task NotifySubtotalUpdatedAsync(SubtotalDto subtotal, CancellationToken ct);
}

/// <summary>
/// Encripta/desencripta secretos sensibles (Access Token de MP) antes de
/// persistirlos. Implementado en Infrastructure con Data Protection API.
/// </summary>
public interface ITokenProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
}

/// <summary>
/// Genera tokens de acceso (JWT) y refresh tokens para la autenticación propia.
/// </summary>
public interface IJwtTokenGenerator
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles);
    string GenerateRefreshToken();
}

/// <summary>
/// Persistencia de refresh tokens, separada del Identity estándar porque
/// es un detalle de nuestra estrategia de sesión, no de Identity en sí.
/// </summary>
public interface IRefreshTokenRepository
{
    Task SaveAsync(Guid userId, string refreshToken, DateTime expiresAt, CancellationToken ct);
    Task<Guid?> GetValidUserIdAsync(string refreshToken, CancellationToken ct);
    Task RevokeAsync(string refreshToken, CancellationToken ct);
}
