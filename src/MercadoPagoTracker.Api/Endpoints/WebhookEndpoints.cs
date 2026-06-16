using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Infrastructure.MercadoPago;
using MercadoPagoTracker.Infrastructure.Persistence.Repositories;

namespace MercadoPagoTracker.Api.Endpoints;

public static class WebhookEndpoints
{
    public static void MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/webhooks/mercadopago", HandleMercadoPagoWebhookAsync)
            .WithTags("Webhooks")
            .AllowAnonymous(); // MP no manda JWT propio; la autenticidad se valida por firma HMAC, no por Bearer token
    }

    /// <summary>
    /// Único trabajo de este endpoint: validar la firma y guardar el evento
    /// crudo en el Outbox. CERO lógica de negocio aquí — eso lo hace el
    /// OutboxProcessorService de forma asíncrona. Responder rápido evita que
    /// MP reintente agresivamente por timeout.
    /// </summary>
    private static async Task<IResult> HandleMercadoPagoWebhookAsync(
        HttpRequest request,
        MercadoPagoWebhookSignatureValidator signatureValidator,
        ICuentaMercadoPagoRepository cuentaRepository,
        ITokenProtector tokenProtector,
        OutboxRepository outboxRepository,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        var xSignature = request.Headers["x-signature"].ToString();
        var xRequestId = request.Headers["x-request-id"].ToString();
        var dataId = request.Query["data.id"].ToString();

        if (string.IsNullOrEmpty(dataId))
        {
            logger.LogWarning("Webhook de MP recibido sin data.id en query string.");
            return Results.BadRequest();
        }

        // MVP mono-cliente: se valida contra el secret de la única cuenta activa.
        // Cuando exista multi-cliente, la URL del webhook deberá incluir el id
        // de la cuenta (ej. /webhooks/mercadopago/{cuentaId}) para saber qué secret usar.
        var cuenta = await cuentaRepository.GetUnicaCuentaActivaAsync(ct);
        if (cuenta is null)
        {
            logger.LogError("Webhook recibido pero no hay ninguna CuentaMercadoPago activa configurada.");
            return Results.Problem(statusCode: 500);
        }

        if (!signatureValidator.IsValid(xSignature, xRequestId, dataId, cuenta.WebhookSecret))
        {
            logger.LogWarning("Firma inválida en webhook de MP para data.id={DataId}.", dataId);
            return Results.Unauthorized();
        }

        string payloadCrudo;
        using (var reader = new StreamReader(request.Body))
        {
            payloadCrudo = await reader.ReadToEndAsync(ct);
        }

        await outboxRepository.AddAsync(dataId, payloadCrudo, ct);

        // 200 OK inmediato: MP considera esto como "notificación recibida".
        // El procesamiento real ocurre después, en background.
        return Results.Ok();
    }
}
