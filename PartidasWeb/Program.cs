using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Options;
using PartidasWeb.Services;

var comandoAdmin = args.Length == 1 && args[0] is "--aprovisionar-administrador" or "--recuperar-administrador" or
    "--habilitar-delegacion-imposibilidad" ? args[0] : null;
var builder = WebApplication.CreateBuilder(comandoAdmin is null ? args : []);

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
builder.Services.AddScoped<DevolucionesSat>();
builder.Services.AddScoped<ImposibilidadEmision>();
builder.Services.AddScoped<ConstanciasFinancieras>();
builder.Services.AddScoped<PersonalMunicipal>();
builder.Services.AddScoped<ConsultasAdministrativas>();
builder.Services.AddScoped<SmtpIdentityMail>();
builder.Services.AddScoped<AvisosOperativos>();
builder.Services.AddScoped<DestinatariosHitos>();
builder.Services.AddScoped<HitosComunicaciones>();
builder.Services.AddScoped<DespachoCorreoTramite>();
builder.Services.AddScoped<ICorreoOperativo, SmtpIdentityMail>();
builder.Services.AddHostedService<DespachoComunicaciones>();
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

if (comandoAdmin is not null)
{
    var usuario = Environment.GetEnvironmentVariable("MIPARTIDA_ADMIN_USUARIO");
    var correo = Environment.GetEnvironmentVariable("MIPARTIDA_ADMIN_CORREO");
    if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(correo) || Console.IsInputRedirected)
    {
        Console.Error.WriteLine("Define MIPARTIDA_ADMIN_USUARIO y MIPARTIDA_ADMIN_CORREO y ejecuta el aprovisionamiento en una terminal interactiva.");
        Environment.ExitCode = 1;
        return;
    }
    Console.Write(comandoAdmin == "--habilitar-delegacion-imposibilidad"
        ? "Contraseña actual (entrada oculta): " : "Nueva contraseña (entrada oculta): ");
    var password = new System.Text.StringBuilder();
    for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
    {
        if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
        else if (!char.IsControl(key.KeyChar) && password.Length < 100) password.Append(key.KeyChar);
    }
    Console.WriteLine();
    await using var scope = app.Services.CreateAsyncScope();
    var personal = scope.ServiceProvider.GetRequiredService<PersonalMunicipal>();
    var ok = comandoAdmin switch
    {
        "--recuperar-administrador" => await personal.RecuperarAdministradorAsync(usuario, correo, password.ToString(), CancellationToken.None),
        "--habilitar-delegacion-imposibilidad" => await personal.HabilitarDelegacionImposibilidadAsync(usuario, correo, password.ToString(), CancellationToken.None),
        _ => await personal.AprovisionarAsync(usuario, correo, password.ToString(), CancellationToken.None)
    };
    password.Clear();
    Console.WriteLine(ok ? "Acceso administrativo configurado." : "La operación administrativa no se autorizó.");
    Environment.ExitCode = ok ? 0 : 1;
    return;
}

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
