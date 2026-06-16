using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Domain.Aggregates;
using MercadoPagoTracker.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace MercadoPagoTracker.Infrastructure.Persistence.Repositories;

public class TransaccionRepository : ITransaccionRepository
{
    private readonly AppDbContext _context;

    public TransaccionRepository(AppDbContext context) => _context = context;

    public async Task<Transaccion?> FindByMpPaymentIdAsync(string mpPaymentId, CancellationToken ct)
    {
        // EF Core traduce la comparación contra el Value Object convertido (HasConversion)
        // sin problema; comparamos directo contra el string crudo del payment id.
        return await _context.Transacciones
            .FirstOrDefaultAsync(t => t.MpPaymentId.Value == mpPaymentId, ct);
    }

    public async Task AddAsync(Transaccion transaccion, CancellationToken ct)
        => await _context.Transacciones.AddAsync(transaccion, ct);

    public async Task<SubtotalDto> GetSubtotalAsync(DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        var desdeUtc = desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var hastaUtc = hasta.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var transaccionesEnRango = await _context.Transacciones
            .Where(t => t.CreadoEn >= desdeUtc && t.CreadoEn <= hastaUtc)
            .Select(t => new { t.Monto.Cantidad, t.Monto.Moneda, t.Estado })
            .ToListAsync(ct);

        if (transaccionesEnRango.Count == 0)
        {
            return new SubtotalDto(0, "ARS", desde, hasta, 0);
        }

        // Approved suma, Refunded/ChargedBack restan el mismo monto que ya habían sumado.
        var total = transaccionesEnRango.Sum(t =>
            t.Estado == EstadoTransaccion.Approved ? t.Cantidad : -t.Cantidad);

        var moneda = transaccionesEnRango.First().Moneda;

        return new SubtotalDto(total, moneda, desde, hasta, transaccionesEnRango.Count);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct) => _context.SaveChangesAsync(ct);
}
