using System.Threading.RateLimiting;

namespace PartidasWeb.Services;

public sealed class RegistryCatalogOptions
{
    public const string Section = "RegistryCatalog";
    public int QueriesPerMinute { get; set; } = 30;
    public string? PrivateRoot { get; set; }
}

public static class RegistryCatalogRegistration
{
    public const string PublicQuery = "ConsultaRegistralPublica";

    public static void AddRegistryCatalog(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(RegistryCatalogOptions.Section).Get<RegistryCatalogOptions>() ?? new();
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.QueriesPerMinute, 1);
        services.AddSingleton(settings);
        services.AddSingleton<PrivateRegistryFiles>();
        services.AddScoped<RegistryOriginals>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PublicQuery, context =>
            {
                var ip = context.Connection.RemoteIpAddress;
                var key = (ip?.IsIPv4MappedToIPv6 == true ? ip.MapToIPv4() : ip)?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.QueriesPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });
    }
}
