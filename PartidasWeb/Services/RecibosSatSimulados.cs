using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace PartidasWeb.Services;

internal sealed record ReciboSatSimulado(string ReferenciaOrden, Guid ExpedienteId, Guid Transaccion,
    decimal Importe, string Moneda, DateTimeOffset CobradoUtc);

public sealed class RecibosSatSimulados(IDataProtectionProvider protection)
{
    internal const string Purpose = "MiPartidaDigital.M04.ReciboSatSimulado.v1";
    private readonly IDataProtector protector = protection.CreateProtector(Purpose);

    internal string Emitir(ReciboSatSimulado recibo) => protector.Protect(JsonSerializer.Serialize(recibo));

    internal ReciboSatSimulado? Verificar(string? comprobante)
    {
        if (string.IsNullOrWhiteSpace(comprobante) || comprobante.Length > 4096)
            return null;
        try
        {
            return JsonSerializer.Deserialize<ReciboSatSimulado>(protector.Unprotect(comprobante.Trim()));
        }
        catch (Exception error) when (error is CryptographicException or JsonException or FormatException)
        {
            return null;
        }
    }
}
