using System.ComponentModel.DataAnnotations;

namespace PartidasWeb.Options;

public sealed class OcrSettings
{
    public const string SectionName = "OcrSettings";
    public bool Enabled { get; set; }
    [Required, Url] public string AzureFunctionEndpoint { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    [Range(1, 300)] public int TimeoutSeconds { get; set; } = 30;
}

public sealed class SatPaymentSettings
{
    public const string SectionName = "SatPaymentSettings";
    public bool Enabled { get; set; }
    [Required, Url] public string BaseUrl { get; set; } = string.Empty;
    [Required] public string MerchantId { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    [Range(1, 300)] public int TimeoutSeconds { get; set; } = 30;
}

public sealed class DigitalSignatureSettings
{
    public const string SectionName = "DigitalSignatureSettings";
    public bool Enabled { get; set; }
    [Required, Url] public string ReFirmAApiUrl { get; set; } = string.Empty;
    [Required, StringLength(20)] public string EntidadRuc { get; set; } = string.Empty;
    public bool EnableLocalSandbox { get; set; }
    [Range(1, 300)] public int TimeoutSeconds { get; set; } = 60;
}
