namespace MercadoPagoTracker.Infrastructure.Persistence;

/// <summary>
/// Refresh token emitido tras un login exitoso, guardado server-side para
/// poder revocarlo (logout) y validarlo en /api/auth/refresh.
/// El valor que viaja en la cookie httpOnly es el mismo que se guarda aquí
/// (para MVP simple); en una versión más estricta se guardaría un hash.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public bool EstaVigente => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
}
