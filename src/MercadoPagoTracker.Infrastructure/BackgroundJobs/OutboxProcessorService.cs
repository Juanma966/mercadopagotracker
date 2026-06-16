using MercadoPagoTracker.Application.Services;
using MercadoPagoTracker.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MercadoPagoTracker.Infrastructure.BackgroundJobs;

/// <summary>
/// Procesa periódicamente los eventos pendientes en la tabla Outbox.
/// Es la pieza central de resiliencia: el webhook solo escribe en esta tabla
/// y responde rápido; este worker es quien realmente llama a la API de MP
/// y aplica los cambios de negocio, con reintentos si algo falla.
///
/// Simple por diseño (PeriodicTimer en vez de Quartz/Hangfire): el volumen
/// esperado (decenas-cientos de eventos/día) no justifica esa complejidad extra.
/// </summary>
public class OutboxProcessorService : BackgroundService
{
    private static readonly TimeSpan IntervaloDePolling = TimeSpan.FromSeconds(5);
    private const int MaxLotePorCiclo = 20;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessorService> _logger;

    public OutboxProcessorService(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(IntervaloDePolling);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcesarLoteAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                // Un fallo en el ciclo completo no debe matar el BackgroundService;
                // simplemente se loguea y se reintenta en el próximo tick.
                _logger.LogError(ex, "Error inesperado en el ciclo de procesamiento del Outbox.");
            }
        }
    }

    private async Task ProcesarLoteAsync(CancellationToken ct)
    {
        // Cada ciclo crea su propio scope: AppDbContext y los repositorios son
        // Scoped (vía AddDbContextPool), no se pueden reutilizar entre ciclos
        // del BackgroundService, que vive como Singleton.
        using var scope = _scopeFactory.CreateScope();

        var outboxRepository = scope.ServiceProvider.GetRequiredService<OutboxRepository>();
        var processor = scope.ServiceProvider.GetRequiredService<PaymentNotificationProcessor>();

        var pendientes = await outboxRepository.GetPendientesParaProcesarAsync(MaxLotePorCiclo, ct);

        foreach (var evento in pendientes)
        {
            await outboxRepository.MarcarProcesandoAsync(evento, ct);

            try
            {
                await processor.ProcessAsync(evento.MpPaymentId, ct);
                await outboxRepository.MarcarProcesadoAsync(evento, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallo al procesar OutboxEvent {Id} (pago {MpPaymentId}). Reintento {RetryCount}.",
                    evento.Id, evento.MpPaymentId, evento.RetryCount + 1);

                await outboxRepository.MarcarFallidoAsync(evento, ex.Message, ct);
            }
        }
    }
}
