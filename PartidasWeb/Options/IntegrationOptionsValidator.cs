using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace PartidasWeb.Options;

public sealed class IntegrationOptionsValidator<TOptions>(IHostEnvironment environment) : IValidateOptions<TOptions>
    where TOptions : class
{
    public ValidateOptionsResult Validate(string? name, TOptions options)
    {
        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(options, new(options), validationResults, validateAllProperties: true);
        var failures = validationResults.SelectMany(x => x.ErrorMessage is null ? [] : new[] { x.ErrorMessage }).ToList();

        if (!environment.IsDevelopment())
        {
            foreach (var property in typeof(TOptions).GetProperties())
            {
                if (property.Name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(property.GetValue(options)?.ToString()))
                {
                    failures.Add($"{property.Name} debe configurarse mediante un proveedor seguro.");
                }

                if (options is DigitalSignatureSettings signature && signature.EnableLocalSandbox)
                {
                    failures.Add("EnableLocalSandbox no puede habilitarse fuera de Desarrollo.");
                }
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
