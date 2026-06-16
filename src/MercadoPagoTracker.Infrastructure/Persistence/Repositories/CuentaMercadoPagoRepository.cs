using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace MercadoPagoTracker.Infrastructure.Persistence.Repositories;

public class CuentaMercadoPagoRepository : ICuentaMercadoPagoRepository
{
    private readonly AppDbContext _context;

    public CuentaMercadoPagoRepository(AppDbContext context) => _context = context;

    public Task<CuentaMercadoPago?> GetUnicaCuentaActivaAsync(CancellationToken ct)
        => _context.CuentasMercadoPago.FirstOrDefaultAsync(c => c.Activa, ct);

    public Task<CuentaMercadoPago?> GetByIdAsync(Guid id, CancellationToken ct)
        => _context.CuentasMercadoPago.FirstOrDefaultAsync(c => c.Id == id, ct);
}
