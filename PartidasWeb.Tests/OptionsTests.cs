using Microsoft.Extensions.Hosting;
using PartidasWeb.Options;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class OptionsTests
{
    [Fact]
    public void DevelopmentOptions_AreAcceptedWithExternalSecrets()
    {
        var validator = new IntegrationOptionsValidator<OcrSettings>(new HostingEnvironment { EnvironmentName = Environments.Development });
        var result = validator.Validate(null, new OcrSettings { Enabled = true, AzureFunctionEndpoint = "https://example.test/ocr", TimeoutSeconds = 30 });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ProductionOptions_RejectMissingSecret()
    {
        var validator = new IntegrationOptionsValidator<SatPaymentSettings>(new HostingEnvironment { EnvironmentName = Environments.Production });
        var result = validator.Validate(null, new SatPaymentSettings
        {
            Enabled = true,
            BaseUrl = "https://example.test/sat",
            MerchantId = "MUNI",
            TimeoutSeconds = 30
        });

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DisabledProvidersAcceptMissingValuesButEnabledMailRequiresAnAuthorizedProfile()
    {
        var environment = new HostingEnvironment { EnvironmentName = Environments.Production };
        Assert.True(new IntegrationOptionsValidator<OcrSettings>(environment).Validate(null, new()).Succeeded);
        Assert.True(new IntegrationOptionsValidator<SatPaymentSettings>(environment).Validate(null, new()).Succeeded);
        Assert.True(new IntegrationOptionsValidator<DigitalSignatureSettings>(environment).Validate(null, new()).Succeeded);
        var mail = new IdentityMailOptionsValidator(environment);
        var settings = new IdentityMailOptions
        {
            Provider = "Mailpit", Host = "localhost", Port = 1025, Sender = "demo@example.test", PublicOrigin = "http://localhost"
        };
        Assert.True(mail.Validate(null, settings).Succeeded);
        settings.Enabled = true;
        Assert.False(mail.Validate(null, settings).Succeeded);
        environment.EnvironmentName = Environments.Development;
        Assert.True(mail.Validate(null, settings).Succeeded);
        settings.Host = "example.test";
        Assert.False(mail.Validate(null, settings).Succeeded);
        settings.Provider = "AuthorizedSmtp";
        settings.PublicOrigin = "https://portal.example.test";
        Assert.False(mail.Validate(null, settings).Succeeded);
        settings.UserName = "fixture";
        settings.Password = "dummy-smtp";
        Assert.False(mail.Validate(null, settings).Succeeded);
        settings.Password = "ficticia";
        Assert.True(mail.Validate(null, settings).Succeeded);
    }

    private sealed class HostingEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "PartidasWeb.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
