using System.Net.Http.Headers;
using System.Text.Json;
using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;
using Microsoft.Extensions.Logging;

namespace MercadoPagoTracker.Infrastructure.MercadoPago;

/// <summary>
/// Implementación concreta de IMercadoPagoClient usando HttpClient.
/// Registrado vía IHttpClientFactory (ver DependencyInjection.cs) para
/// reutilizar conexiones y evitar el clásico problema de socket exhaustion.
/// </summary>
public class MercadoPagoClient : IMercadoPagoClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MercadoPagoClient> _logger;

    public MercadoPagoClient(HttpClient httpClient, ILogger<MercadoPagoClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<MpPaymentResponse> GetPaymentAsync(string accessToken, string mpPaymentId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/v1/payments/{mpPaymentId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Error consultando pago {MpPaymentId} en MP: {StatusCode} - {Body}", mpPaymentId, response.StatusCode, body);
            throw new HttpRequestException($"Mercado Pago respondió {response.StatusCode} al consultar el pago {mpPaymentId}.");
        }

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream, cancellationToken: ct);

        return new MpPaymentResponse(
            Id: json.GetProperty("id").ToString(),
            Status: json.GetProperty("status").GetString() ?? string.Empty,
            TransactionAmount: json.GetProperty("transaction_amount").GetDecimal(),
            CurrencyId: json.GetProperty("currency_id").GetString() ?? "ARS");
    }
}
