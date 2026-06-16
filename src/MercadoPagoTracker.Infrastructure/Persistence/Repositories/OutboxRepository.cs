using Microsoft.EntityFrameworkCore;

namespace MercadoPagoTracker.Infrastructure.Persistence.Repositories;

/// <summary>
/// No expuesto como Port en Application porque el Outbox es 100% un detalle
/// de infraestructura/resiliencia, no un concepto del dominio de negocio.
/// Lo consume directamente el OutboxProcessorService (también en Infrastructure).
/// </summary>
public class OutboxRepository
{
    private readonly AppDbContext _context;

    public OutboxRepository(AppDbContext context) => _context = context;

    public async Task AddAsync(string mpPaymentId, string payloadCrudo, CancellationToken ct)
    {
        var evento = new OutboxEvent
        {
            MpPaymentId = mpPaymentId,
            PayloadCrudo = payloadCrudo
        };

        await _context.OutboxEvents.AddAsync(evento, ct);
        await _context.SaveChangesAsync(ct);
    }

    public Task<List<OutboxEvent>> GetPendientesParaProcesarAsync(int maxLote, CancellationToken ct)
    {
        var ahora = DateTime.UtcNow;

        return _context.OutboxEvents
            .Where(e => e.Estado == OutboxEstado.Pending ||
                        (e.Estado == OutboxEstado.Failed && e.NextRetryAt != null && e.NextRetryAt <= ahora))
            .OrderBy(e => e.CreadoEn)
            .Take(maxLote)
            .ToListAsync(ct);
    }

    public async Task MarcarProcesandoAsync(OutboxEvent evento, CancellationToken ct)
    {
        evento.Estado = OutboxEstado.Processing;
        await _context.SaveChangesAsync(ct);
    }

    public async Task MarcarProcesadoAsync(OutboxEvent evento, CancellationToken ct)
    {
        evento.Estado = OutboxEstado.Processed;
        evento.ProcesadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
    }

    public async Task MarcarFallidoAsync(OutboxEvent evento, string error, CancellationToken ct)
    {
        evento.Estado = OutboxEstado.Failed;
        evento.RetryCount += 1;
        evento.UltimoError = error;

        // Backoff exponencial simple, con tope de 30 minutos entre reintentos.
        var segundosEspera = Math.Min(Math.Pow(2, evento.RetryCount) * 10, 1800);
        evento.NextRetryAt = DateTime.UtcNow.AddSeconds(segundosEspera);

        await _context.SaveChangesAsync(ct);
    }
}
