using Microsoft.Extensions.Hosting;
using PartidasWeb.Options;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class OptionsTests
{
    [Fact]
    public void DevelopmentOptions_AreAcceptedWithExternalSecrets()
    {
        var validator = new IntegrationOptionsValidator<OcrSettings>(new HostingEnvironment { EnvironmentName = Environments.Development });
        var result = validator.Validate(null, new OcrSettings { AzureFunctionEndpoint = "https://example.test/ocr", TimeoutSeconds = 30 });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ProductionOptions_RejectMissingSecret()
    {
        var validator = new IntegrationOptionsValidator<SatPaymentSettings>(new HostingEnvironment { EnvironmentName = Environments.Production });
        var result = validator.Validate(null, new SatPaymentSettings
        {
            BaseUrl = "https://example.test/sat",
            MerchantId = "MUNI",
            TimeoutSeconds = 30
        });

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class HostingEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "PartidasWeb.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
