using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;

if (args is not [var root] || !Guid.TryParseExact(Path.GetFileName(root), "N", out var id))
    throw new InvalidOperationException("Indica la raíz desechable generada por el lanzador.");
var dbName = $"MiPartidaDigitalV2_Rendimiento_{id:N}";
var connection = new SqlConnectionStringBuilder
{
    DataSource = @"(localdb)\MSSQLLocalDB", InitialCatalog = dbName,
    IntegratedSecurity = true, Encrypt = false, Pooling = false
};
await using (var sql = new SqlConnection(connection.ConnectionString))
{
    await sql.OpenAsync();
    await using var cmd = sql.CreateCommand();
    cmd.CommandText = "SELECT DB_NAME(), CAST(SERVERPROPERTY('IsLocalDB') AS int), physical_name FROM sys.database_files";
    await using var rows = await cmd.ExecuteReaderAsync();
    var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    while (await rows.ReadAsync())
    {
        if (rows.GetString(0) != dbName || rows.GetInt32(1) != 1) throw new InvalidOperationException("Destino SQL inválido.");
        files.Add(Path.GetFullPath(rows.GetString(2)));
    }
    if (!files.SetEquals(new[] { Path.Combine(root, "rendimiento.mdf"), Path.Combine(root, "rendimiento_log.ldf") }))
        throw new InvalidOperationException("Archivos SQL fuera de la raíz desechable.");
}
var password = Environment.GetEnvironmentVariable("MIPARTIDA_PERF_PASSWORD");
if (string.IsNullOrEmpty(password) || !Regex.IsMatch(password, @"^Perf!A[a-f0-9]{32}$"))
    throw new InvalidOperationException("Falta la contraseña ficticia de este entorno.");

var builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddDbContext<AuditoriaDbContext>(o => o.UseSqlServer(connection.ConnectionString));
builder.Services.AddDbContext<IdentityDbContext>(o => o.UseSqlServer(connection.ConnectionString,
    sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")));
builder.Services.AddV2Identity(builder.Configuration.GetSection("IdentityMail"));
await using var app = builder.Build();
await using var scope = app.Services.CreateAsyncScope();
var services = scope.ServiceProvider;
var business = services.GetRequiredService<AuditoriaDbContext>();
await services.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
await business.Database.MigrateAsync();
if (await services.GetRequiredService<IdentityDbContext>().Users.AnyAsync() || await business.ActasRegistrales.AnyAsync())
    throw new InvalidOperationException("La fixture requiere una base nueva.");

var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
Ensure(await roles.CreateAsync(new IdentityRole(ApplicationRoles.Ciudadano)));
var users = services.GetRequiredService<UserManager<ApplicationUser>>();
var workflows = new MvcWorkflowServices(business);
for (var i = 1; i <= 102; i++)
{
    var dni = $"{96000000 + i}";
    var person = new ApplicationUser
    {
        UserName = dni, Dni = dni, NombreCompleto = $"Persona ficticia {i:D3}",
        Email = $"rendimiento{i:D3}@example.test", EmailConfirmed = true, ReniecCheckedAt = DateTimeOffset.UtcNow
    };
    Ensure(await users.CreateAsync(person, password));
    Ensure(await users.AddToRoleAsync(person, ApplicationRoles.Ciudadano));
    await workflows.CreateActaAsync(new ActaEditViewModel
    {
        TipoActa = TipoActa.Nacimiento, NumeroActa = $"PERF-{i:D3}", Anio = 2000, AnioHecho = 1999,
        TitularPrincipal = $"Titular ficticio {i:D3}", DniTitularPrincipal = dni, VisibleEnConsulta = true
    });
}
Console.WriteLine("Fixture creada con 102 cuentas y 102 actas físicas ficticias.");

static void Ensure(IdentityResult result)
{
    if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
}
