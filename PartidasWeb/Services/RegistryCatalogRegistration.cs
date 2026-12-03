using System.Threading.RateLimiting;

namespace PartidasWeb.Services;

public sealed class RegistryCatalogOptions
{
    public const string Section = "RegistryCatalog";
    public int QueriesPerMinute { get; set; } = 30;
    public bool FictionalCitizenSearch { get; set; }
    public int CitizenQueriesPerMinute { get; set; } = 10;
    public int CitizenQueriesPerHour { get; set; } = 100;
    public int CitizenIpQueriesPerMinute { get; set; } = 60;
    public int CitizenResultLimit { get; set; } = 50;
    public int ImportMaxRows { get; set; } = 1000;
    public int ImportMaxBytes { get; set; } = 10 * 1024 * 1024;
    public string? PrivateRoot { get; set; }
}

public static class RegistryCatalogRegistration
{
    public const string PublicQuery = "ConsultaRegistralPublica";

    public static void AddRegistryCatalog(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(RegistryCatalogOptions.Section).Get<RegistryCatalogOptions>() ?? new();
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.QueriesPerMinute, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.CitizenQueriesPerMinute, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.CitizenQueriesPerHour, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.CitizenIpQueriesPerMinute, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.CitizenResultLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.ImportMaxRows, 1);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.ImportMaxBytes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.ImportMaxBytes, ImportacionCatalogo.LimiteHttp - 65536);
        services.AddSingleton(settings);
        services.AddSingleton<LimitesConsultaRegistral>();
        services.AddScoped<CatalogoRegistral>();
        services.AddScoped<ImportacionCatalogo>();
        services.AddSingleton<PrivateRegistryFiles>();
        services.AddScoped<RegistryOriginals>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PublicQuery, context =>
            {
                return RateLimitPartition.GetFixedWindowLimiter(IpKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.QueriesPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });
    }

    internal static string IpKey(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;
        return (ip?.IsIPv4MappedToIPv6 == true ? ip.MapToIPv4() : ip)?.ToString() ?? "unknown";
    }
}

public sealed class LimitesConsultaRegistral(RegistryCatalogOptions options) : IDisposable
{
    private readonly PartitionedRateLimiter<string> porIp = Ventana(options.CitizenIpQueriesPerMinute, TimeSpan.FromMinutes(1));
    private readonly PartitionedRateLimiter<string> porDni = PartitionedRateLimiter.CreateChained(
        Ventana(options.CitizenQueriesPerMinute, TimeSpan.FromMinutes(1)), Ventana(options.CitizenQueriesPerHour, TimeSpan.FromHours(1)));

    public bool Permitir(string ciudadano, string ip, bool porDocumento)
    {
        using var origen = porIp.AttemptAcquire(ip);
        if (!origen.IsAcquired)
            return false;
        if (!porDocumento)
            return true;
        using var persona = porDni.AttemptAcquire(ciudadano);
        return persona.IsAcquired;
    }

    private static PartitionedRateLimiter<string> Ventana(int limite, TimeSpan tiempo) =>
        PartitionedRateLimiter.Create<string, string>(id => RateLimitPartition.GetSlidingWindowLimiter(id, _ =>
            new SlidingWindowRateLimiterOptions { PermitLimit = limite, Window = tiempo, SegmentsPerWindow = 12, QueueLimit = 0 }));

    public void Dispose()
    {
        porIp.Dispose();
        porDni.Dispose();
    }
}
