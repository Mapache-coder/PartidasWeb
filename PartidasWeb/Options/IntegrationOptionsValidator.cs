using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace PartidasWeb.Options;

public sealed class IntegrationOptionsValidator<TOptions>(IHostEnvironment environment) : IValidateOptions<TOptions>
    where TOptions : class
{
    public ValidateOptionsResult Validate(string? name, TOptions options)
    {
        if (options is OcrSettings { Enabled: false } or SatPaymentSettings { Enabled: false }
            or DigitalSignatureSettings { Enabled: false, EnableLocalSandbox: false })
            return ValidateOptionsResult.Success;

        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(options, new(options), validationResults, validateAllProperties: true);
        var failures = validationResults.SelectMany(x => x.ErrorMessage is null ? [] : new[] { x.ErrorMessage }).ToList();

        if (!environment.IsDevelopment())
        {
            if (options is DigitalSignatureSettings { EnableLocalSandbox: true })
                failures.Add("EnableLocalSandbox no puede habilitarse fuera de Desarrollo.");

            foreach (var property in typeof(TOptions).GetProperties())
            {
                if (property.Name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) &&
                    !IntegrationSecret.IsConfigured(property.GetValue(options)?.ToString()))
                {
                    failures.Add($"{property.Name} debe configurarse mediante un proveedor seguro.");
                }
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}

internal static class IntegrationSecret
{
    internal static bool IsConfigured(string? value)
    {
        var secret = value?.Trim();
        return !string.IsNullOrEmpty(secret)
            && !secret.Equals("dummy", StringComparison.OrdinalIgnoreCase)
            && !secret.StartsWith("dummy-", StringComparison.OrdinalIgnoreCase)
            && !secret.StartsWith("dummy_", StringComparison.OrdinalIgnoreCase);
    }
}
