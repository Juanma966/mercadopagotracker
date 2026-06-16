using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MercadoPagoTracker.Infrastructure.Security;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _context;

    public RefreshTokenRepository(AppDbContext context) => _context = context;

    public async Task SaveAsync(Guid userId, string refreshToken, DateTime expiresAt, CancellationToken ct)
    {
        await _context.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = userId,
            Token = refreshToken,
            ExpiresAt = expiresAt
        }, ct);

        await _context.SaveChangesAsync(ct);
    }

    public async Task<Guid?> GetValidUserIdAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await _context.RefreshTokens
            .FirstOrDefaultAsync(r => r.Token == refreshToken, ct);

        return stored is { } token && token.EstaVigente ? token.UserId : null;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await _context.RefreshTokens.FirstOrDefaultAsync(r => r.Token == refreshToken, ct);
        if (stored is null) return;

        stored.RevokedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
    }
}
