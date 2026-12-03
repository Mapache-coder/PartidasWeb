using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Options;
using PartidasWeb.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AuditActionFilter>();
    options.Filters.Add<CitizenSessionActivityFilter>();
});
builder.Services.AddPortalAccess();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, PortalAuthorizationResultHandler>();
builder.Services.AddDbContext<AuditoriaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")));

builder.Services.AddScoped<MvcWorkflowServices>();
builder.Services.AddScoped<SolicitudesCiudadanas>();
builder.Services.AddScoped<PagosSatV2>();
builder.Services.AddSingleton<RecibosSatSimulados>();
builder.Services.AddHostedService<VencimientoSatV2>();
var atencionDigital = builder.Configuration.GetSection(AtencionDigitalOptions.Section).Get<AtencionDigitalOptions>() ?? new();
ArgumentOutOfRangeException.ThrowIfLessThan(atencionDigital.MaxPdfBytes, 5);
ArgumentOutOfRangeException.ThrowIfGreaterThan(atencionDigital.MaxPdfBytes, 25 * 1024 * 1024);
builder.Services.AddSingleton(atencionDigital);
builder.Services.AddScoped<AtencionPagadaService>();
builder.Services.AddHostedService<DespachoAtencionPagada>();
builder.Services.AddSingleton(builder.Configuration.GetSection(CertificacionOptions.Section).Get<CertificacionOptions>() ?? new());
builder.Services.AddSingleton<PdfEmisionSimulada>();
builder.Services.AddScoped<CertificacionSimulada>();
builder.Services.AddRegistryCatalog(builder.Configuration);
builder.Services.AddV2Identity(builder.Configuration.GetSection(IdentityMailOptions.SectionName));

builder.Services.AddOptions<OcrSettings>()
    .Bind(builder.Configuration.GetSection(OcrSettings.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<SatPaymentSettings>()
    .Bind(builder.Configuration.GetSection(SatPaymentSettings.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<DigitalSignatureSettings>()
    .Bind(builder.Configuration.GetSection(DigitalSignatureSettings.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<OcrSettings>, IntegrationOptionsValidator<OcrSettings>>();
builder.Services.AddSingleton<IValidateOptions<SatPaymentSettings>, IntegrationOptionsValidator<SatPaymentSettings>>();
builder.Services.AddSingleton<IValidateOptions<DigitalSignatureSettings>, IntegrationOptionsValidator<DigitalSignatureSettings>>();

builder.Services.AddScoped<RegistroCivilPersistenceService>();
builder.Services.AddScoped<PaymentPersistenceService>();
builder.Services.AddHttpClient<IOcrService, OcrService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<OcrSettings>>().Value;
    if (settings.Enabled)
    {
        client.BaseAddress = new Uri(settings.AzureFunctionEndpoint);
        client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
    }
});
builder.Services.AddHttpClient<ISatPaymentService, SatPaymentService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<SatPaymentSettings>>().Value;
    if (settings.Enabled)
    {
        client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
    }
});
builder.Services.AddScoped<IDigitalSignatureService, DigitalSignatureService>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<PortalAuditMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
