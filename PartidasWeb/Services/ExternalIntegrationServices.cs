using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using PartidasWeb.Options;

namespace PartidasWeb.Services;

public sealed record IntegrationResult<T>(bool Succeeded, T? Value, string? ErrorCode, bool IsPending = false);
public sealed record OcrExtraction(string? TitularPrincipal, string? NumeroActa, decimal? Confidence, string? ModelVersion);
public sealed record PaymentStatus(string Status, string? ProviderReference);
public sealed record SignatureResult(string DocumentReference, string SignatureHash);

public interface IOcrService
{
    Task<IntegrationResult<OcrExtraction>> ExtractAsync(Stream document, string fileName, Guid correlationId, CancellationToken cancellationToken = default);
}

public interface ISatPaymentService
{
    Task<IntegrationResult<PaymentStatus>> GetStatusAsync(string idempotencyKey, Guid correlationId, CancellationToken cancellationToken = default);
}

public interface IDigitalSignatureService
{
    Task<IntegrationResult<SignatureResult>> SignAsync(string documentReference, Guid correlationId, CancellationToken cancellationToken = default);
}

public sealed class OcrService(HttpClient client, IOptions<OcrSettings> options, ILogger<OcrService> logger) : IOcrService
{
    public async Task<IntegrationResult<OcrExtraction>> ExtractAsync(Stream document, string fileName, Guid correlationId, CancellationToken cancellationToken = default)
    {
        if (!options.Value.Enabled)
            return new(false, null, "OCR_DESHABILITADO");

        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(document), "document", fileName);
        using var request = new HttpRequestMessage(HttpMethod.Post, string.Empty) { Content = content };
        request.Headers.Add("X-Correlation-Id", correlationId.ToString());
        if (!string.IsNullOrWhiteSpace(options.Value.ApiKey))
        {
            request.Headers.Add("X-Api-Key", options.Value.ApiKey);
        }

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("OCR rechazó la solicitud {CorrelationId} con estado {StatusCode}", correlationId, response.StatusCode);
                return new(false, null, "OCR_RESPUESTA_INVALIDA");
            }

            var extraction = await response.Content.ReadFromJsonAsync<OcrExtraction>(cancellationToken);
            return extraction is null
                ? new(false, null, "OCR_RESPUESTA_INVALIDA")
                : new(true, extraction, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, null, "OCR_TIMEOUT", true);
        }
        catch (HttpRequestException)
        {
            return new(false, null, "OCR_NO_DISPONIBLE", true);
        }
    }
}

public sealed class SatPaymentService(HttpClient client, IOptions<SatPaymentSettings> options, ILogger<SatPaymentService> logger) : ISatPaymentService
{
    public async Task<IntegrationResult<PaymentStatus>> GetStatusAsync(string idempotencyKey, Guid correlationId, CancellationToken cancellationToken = default)
    {
        if (!options.Value.Enabled)
            return new(false, null, "SAT_DESHABILITADO", true);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"payments/{Uri.EscapeDataString(idempotencyKey)}");
        request.Headers.Add("X-Correlation-Id", correlationId.ToString());
        request.Headers.Add("X-Merchant-Id", options.Value.MerchantId);
        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("SAT devolvió estado no exitoso para {CorrelationId}", correlationId);
                return new(false, null, "SAT_RESPUESTA_INVALIDA", true);
            }

            var status = await response.Content.ReadFromJsonAsync<PaymentStatus>(cancellationToken);
            return status is null || string.IsNullOrWhiteSpace(status.Status)
                ? new(false, null, "SAT_ESTADO_DESCONOCIDO", true)
                : new(true, status, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, null, "SAT_TIMEOUT", true);
        }
        catch (HttpRequestException)
        {
            return new(false, null, "SAT_NO_DISPONIBLE", true);
        }
    }
}

public sealed class DigitalSignatureService(IOptions<DigitalSignatureSettings> options) : IDigitalSignatureService
{
    public Task<IntegrationResult<SignatureResult>> SignAsync(string documentReference, Guid correlationId, CancellationToken cancellationToken = default)
    {
        if (options.Value.EnableLocalSandbox)
        {
            return Task.FromResult(new IntegrationResult<SignatureResult>(
                true,
                new SignatureResult(documentReference, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(documentReference)))),
                null));
        }

        return Task.FromResult(new IntegrationResult<SignatureResult>(false, null, "FIRMA_NO_IMPLEMENTADA"));
    }
}
