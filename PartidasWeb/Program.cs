using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Options;
using PartidasWeb.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options => options.Filters.Add<AuditActionFilter>());
builder.Services.AddScoped<AuditActionFilter>();
builder.Services.AddDbContext<AuditoriaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")));

builder.Services.AddScoped<MvcWorkflowServices>();

builder.Services.AddOptions<OcrSettings>()
    .Bind(builder.Configuration.GetSection(OcrSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<SatPaymentSettings>()
    .Bind(builder.Configuration.GetSection(SatPaymentSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<DigitalSignatureSettings>()
    .Bind(builder.Configuration.GetSection(DigitalSignatureSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<OcrSettings>, IntegrationOptionsValidator<OcrSettings>>();
builder.Services.AddSingleton<IValidateOptions<SatPaymentSettings>, IntegrationOptionsValidator<SatPaymentSettings>>();
builder.Services.AddSingleton<IValidateOptions<DigitalSignatureSettings>, IntegrationOptionsValidator<DigitalSignatureSettings>>();

builder.Services.AddScoped<RegistroCivilPersistenceService>();
builder.Services.AddScoped<PaymentPersistenceService>();
builder.Services.AddHttpClient<IOcrService, OcrService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<OcrSettings>>().Value;
    client.BaseAddress = new Uri(settings.AzureFunctionEndpoint);
    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
});
builder.Services.AddHttpClient<ISatPaymentService, SatPaymentService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<SatPaymentSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
});
builder.Services.AddHttpClient<IDigitalSignatureService, DigitalSignatureService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<DigitalSignatureSettings>>().Value;
    client.BaseAddress = new Uri(settings.ReFirmAApiUrl);
    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
});
builder.Services.AddIdentity<ApplicationUser, Microsoft.AspNetCore.Identity.IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<IdentityDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Cuenta/Login";
    options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    options.SlidingExpiration = true;
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Ciudadano", policy => policy.RequireRole("Ciudadano"));
    options.AddPolicy("OperadorMesaPartes", policy => policy.RequireRole("OperadorMesaPartes", "Registrador", "Administrador"));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
