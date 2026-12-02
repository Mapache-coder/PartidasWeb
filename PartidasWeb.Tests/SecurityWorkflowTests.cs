using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PartidasWeb.Controllers;
using PartidasWeb.Data;
using PartidasWeb.Filters;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class SecurityWorkflowTests : IClassFixture<SecurityWorkflowTests.Portal>
{
    private readonly Portal portal;

    public SecurityWorkflowTests(Portal portal) => this.portal = portal;

    [Fact]
    public async Task CatalogRequiresLivePermissionAndRejectsStaleOrUnprotectedWrites()
    {
        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var worker = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        using var maintainer = await portal.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        using var administrator = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        using var signer = await portal.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var visitor = portal.Client();

        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/Cuenta/Login")).StatusCode);
        foreach (var client in new[] { visitor, citizen, worker, administrator, signer })
        {
            foreach (var action in new[] { "Index", $"Details/{portal.Record}", "Create", $"Edit/{portal.Record}" })
                Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/RegistroCivil/" + action)).StatusCode);
        }

        const string createPath = "/RegistroCivil/Create";
        const string editPath = "/RegistroCivil/Edit";
        var form = new Dictionary<string, string>
        {
            ["TipoActa"] = "0", ["NumeroActa"] = "999", ["Anio"] = "2026", ["TitularPrincipal"] = "Alta ficticia"
        };
        var create = await Portal.ReadFormAsync(maintainer, createPath);
        using (var unprotected = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.BadRequest, unprotected.StatusCode);
        Assert.False(await portal.HasActaAsync("999"));
        form["__RequestVerificationToken"] = Portal.Token(create);
        using (var created = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.True(await portal.HasActaAsync("999"));

        var counts = await portal.CountRecordsAsync();
        using (var duplicate = await Portal.PostAsync(maintainer, createPath, form))
        {
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            var html = WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync());
            Assert.Contains("Ya existe un acta con el mismo tipo, número y año", html);
            Assert.Contains("Alta ficticia", html);
        }
        Assert.Equal(counts, await portal.CountRecordsAsync());

        portal.FailNextCatalogSave();
        form["NumeroActa"] = "998";
        using (var persistenceError = await Portal.PostAsync(maintainer, createPath, form))
            Assert.Equal(HttpStatusCode.InternalServerError, persistenceError.StatusCode);
        Assert.Equal(counts, await portal.CountRecordsAsync());

        var edit = await Portal.ReadFormAsync(maintainer, $"{editPath}/{portal.Record}");
        form["ActaRegistralId"] = portal.Record.ToString();
        form["NumeroActa"] = "900";
        form["TitularPrincipal"] = "Edición ficticia";
        form["RowVersion"] = Convert.ToBase64String(new byte[8]);
        form["__RequestVerificationToken"] = Portal.Token(edit);
        using (var stale = await Portal.PostAsync(maintainer, editPath, form))
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(Portal.PrivateName, await portal.GetNameAsync());

        form["RowVersion"] = Convert.ToBase64String(Portal.Version);
        form["NumeroActa"] = "999";
        using (var duplicateEdit = await Portal.PostAsync(maintainer, editPath, form))
            Assert.Equal(HttpStatusCode.Conflict, duplicateEdit.StatusCode);
        Assert.Equal(Portal.PrivateName, await portal.GetNameAsync());
        form["NumeroActa"] = "900";
        using (var saved = await Portal.PostAsync(maintainer, editPath, form))
            Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.Equal("Edición ficticia", await portal.GetNameAsync());

        var audit = await portal.AuditAsync();
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Create" && entry.Resultado == ResultadoAuditoria.Exito);
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Create" && entry.Resultado == ResultadoAuditoria.Error && entry.CodigoError == "ERROR_MVC");
        foreach (var action in new[] { "RegistroCivil.Create", "RegistroCivil.Edit" })
            Assert.Contains(audit, entry => entry.Operacion == action && entry.Resultado == ResultadoAuditoria.Rechazo && entry.CodigoError == "ACTA_DUPLICADA");
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Edit" && entry.CodigoError == "CONFLICTO_CONCURRENCIA");
        Assert.Contains(audit, entry => entry.Operacion == "RegistroCivil.Edit" && entry.CodigoError == "ACCESO_DENEGADO");
        Assert.DoesNotContain(audit, entry => entry.ActorId is "80000001" or "mantenimiento");

        await portal.RevokeMaintenanceAsync();
        form["TitularPrincipal"] = "Cambio sin permiso";
        using (var forbidden = await Portal.PostAsync(maintainer, editPath, form))
        {
            Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
            Assert.StartsWith("/Cuenta/AccesoDenegado", forbidden.Headers.Location?.AbsolutePath);
        }
        Assert.Equal("Edición ficticia", await portal.GetNameAsync());
    }

    [Fact]
    public async Task CitizenOwnershipAndWorkerAssignmentAreEnforcedWithoutLegacyWrites()
    {
        using var owner = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        using var other = await portal.SignInAsync("80000002", LoginProfile.Ciudadano);
        using var unbound = await portal.SignInAsync("80000003", LoginProfile.Ciudadano);
        using var worker = await portal.SignInAsync("operador", LoginProfile.PersonalMunicipal);
        using var signer = await portal.SignInAsync("firmante", LoginProfile.PersonalMunicipal);
        using var administrator = await portal.SignInAsync("administrador", LoginProfile.PersonalMunicipal);
        using var visitor = portal.Client();

        var invalidLogin = await Portal.ReadFormAsync(visitor, "/Cuenta/Login");
        using (var denied = await Portal.PostAsync(visitor, "/Cuenta/Login", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(invalidLogin), ["Profile"] = "Ciudadano",
            ["UserName"] = "80000001", ["Password"] = "Incorrecta!123"
        }))
        {
            Assert.Equal(HttpStatusCode.OK, denied.StatusCode);
            Assert.Contains("No se pudo validar el usuario", WebUtility.HtmlDecode(await denied.Content.ReadAsStringAsync()));
        }
        Assert.Equal(HttpStatusCode.Redirect, (await visitor.GetAsync("/RegistroCivil/Seguimiento")).StatusCode);
        Assert.Contains(await portal.AuditAsync(), entry =>
            entry.Operacion == "Cuenta.Login" && entry.Resultado == ResultadoAuditoria.Rechazo);

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/RegistroCivil/Seguimiento/{portal.Request}")).StatusCode);
        var correction = await Portal.ReadFormAsync(owner, $"/RegistroCivil/Subsanacion/{portal.Correction}");
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/RegistroCivil/Subsanacion/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/RegistroCivil/Subsanacion/{portal.Correction}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/RegistroCivil/Seguimiento/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await unbound.GetAsync("/RegistroCivil/Seguimiento")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/RegistroCivil/Descargar/{portal.Request}")).StatusCode);
        var before = await portal.CountRecordsAsync();
        using (var request = await Portal.PostAsync(owner, "/RegistroCivil/Solicitar", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(correction),
            ["TipoActa"] = "0", ["CiudadanoId"] = "80000001", ["NumeroActa"] = "888", ["Anio"] = "2026"
        }))
            Assert.Equal(HttpStatusCode.ServiceUnavailable, request.StatusCode);
        Assert.Equal(before, await portal.CountRecordsAsync());

        var inbox = await Portal.ReadFormAsync(worker, "/MesaPartes/Bandeja");
        Assert.Contains("ASIGNADO", inbox);
        Assert.DoesNotContain("EXPIRADO", inbox);
        Assert.DoesNotContain("SIN-VINCULO", inbox);
        Assert.Equal(HttpStatusCode.OK, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Expired}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.GetAsync($"/MesaPartes/Revisar/{portal.Unassigned}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await signer.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await administrator.GetAsync($"/MesaPartes/Revisar/{portal.Request}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await administrator.GetAsync("/MesaPartes/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await worker.GetAsync("/MesaPartes/Reportes")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await signer.GetAsync("/MesaPartes/Reportes")).StatusCode);
    }

    [Fact]
    public async Task PublicResponseIsNeutralAndAuditRecordsActualOutcomes()
    {
        using var visitor = portal.Client();
        using var citizen = await portal.SignInAsync("80000001", LoginProfile.Ciudadano);
        const string path = "/MesaPartes/Validar";
        var neutral = await visitor.GetStringAsync(path);
        Assert.Contains("No hay una emisión verificable para esta consulta.", neutral);
        foreach (var query in new[] { $"?id={portal.Request}", "?id=invalido", $"?codigo={Guid.NewGuid()}" })
            Assert.Equal(neutral, await visitor.GetStringAsync(path + query));
        Assert.Equal(neutral, await citizen.GetStringAsync(path + $"?id={portal.Request}"));
        Assert.DoesNotContain(Portal.PrivateName, neutral);
        Assert.DoesNotContain("80000001", neutral);
        Assert.DoesNotContain("Firma digital", neutral);
        Assert.DoesNotContain("/MesaPartes/Revisar", neutral);

        var searchForm = await Portal.ReadFormAsync(citizen, "/RegistroCivil/Buscar");
        using var search = await Portal.PostAsync(citizen, "/RegistroCivil/Buscar", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(searchForm),
            ["TipoActa"] = "0", ["NumeroActa"] = "900", ["Anio"] = "2026"
        });
        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
        var matches = await search.Content.ReadAsStringAsync();
        Assert.Contains("900/2026", matches);
        Assert.DoesNotContain("80000100", matches);
        Assert.DoesNotContain(Portal.PrivateName, matches);
        Assert.DoesNotContain("Edición ficticia", WebUtility.HtmlDecode(matches));

        var audit = await portal.AuditAsync();
        var entries = audit.Where(x => x is { Operacion: "MesaPartes.Validar", CodigoError: "SIN_EMISION_VERIFICABLE" }).ToArray();
        Assert.NotEmpty(entries);
        Assert.Contains(entries, entry => entry.ActorId is null);
        Assert.Contains(entries, entry => entry.ActorId is { Length: 20 });
        Assert.All(entries, entry =>
        {
            Assert.Equal(ResultadoAuditoria.Pendiente, entry.Resultado);
            Assert.Equal("MesaPartes", entry.Recurso);
            Assert.Null(entry.ExpedienteId);
            Assert.NotEqual(Guid.Empty, entry.CorrelationId);
        });
        Assert.Equal(entries.Length, entries.Select(entry => entry.CorrelationId).Distinct().Count());
    }

    [Fact]
    public async Task FailedAuditPreservesDenialAndEmitsCorrelatedDiagnostic()
    {
        using var visitor = portal.Client();
        var initial = await portal.CountRecordsAsync();
        portal.FailNextAudit();
        using var response = await visitor.GetAsync("/RegistroCivil/Create");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(initial, await portal.CountRecordsAsync());
        var diagnostic = await portal.AuditFailure.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Contains("RegistroCivil.Create", diagnostic);
        Assert.Matches(@"Correlación [0-9a-f-]{36}", diagnostic);
        Assert.DoesNotContain("fixture sensible", diagnostic);
    }

    public sealed class Portal : IAsyncLifetime
    {
        internal const string PrivateName = "Titular ficticio reservado";
        private const string Password = "Ficticio!123";
        internal static readonly byte[] Version = [1, 2, 3, 4, 5, 6, 7, 8];
        private WebApplication app = null!;
        private Uri address = null!;
        private readonly Assignments assignments = new();
        private readonly AuditInterceptor auditInterceptor = new();
        private readonly DiagnosticProvider diagnostics = new();

        internal Guid Request { get; } = Guid.NewGuid();
        internal Guid Expired { get; } = Guid.NewGuid();
        internal Guid Unassigned { get; } = Guid.NewGuid();
        internal Guid Record { get; } = Guid.NewGuid();
        internal Guid Correction { get; } = Guid.NewGuid();
        internal Task<string> AuditFailure => diagnostics.Message.Task;
        internal void FailNextAudit() => auditInterceptor.FailNext = true;
        internal void FailNextCatalogSave() => auditInterceptor.FailCatalog = true;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ApplicationName = typeof(RegistroCivilController).Assembly.GetName().Name,
                EnvironmentName = "Development"
            });
            builder.Logging.ClearProviders();
            builder.Logging.AddProvider(diagnostics);
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var database = Guid.NewGuid().ToString();
            builder.Services.AddDbContext<IdentityDbContext>(options => options.UseInMemoryDatabase(database + "-identity"));
            builder.Services.AddDbContext<AuditoriaDbContext>(options => options.UseInMemoryDatabase(database + "-business").AddInterceptors(auditInterceptor));
            builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<IdentityDbContext>();
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Cuenta/Login";
                options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
            });
            builder.Services.AddPortalAccess();
            builder.Services.AddSingleton<IAssignedExpedientes>(assignments);
            builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PortalAuthorizationResultHandler>();
            builder.Services.AddScoped<MvcWorkflowServices>();
            builder.Services.AddControllersWithViews(options => options.Filters.Add<AuditActionFilter>());

            app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseMiddleware<PortalAuditMiddleware>();
            app.UseAuthorization();
            app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

            await using var scope = app.Services.CreateAsyncScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in new[] { ApplicationRoles.Ciudadano, ApplicationRoles.OperadorMesaPartes, ApplicationRoles.Registrador, ApplicationRoles.Administrador })
                Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);

            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await CreateUserAsync(users, "80000001", ApplicationRoles.Ciudadano, "80000001", new Claim("Dni", "80000001"));
            await CreateUserAsync(users, "80000002", ApplicationRoles.Ciudadano, "80000002", new Claim("Dni", "80000002"));
            await CreateUserAsync(users, "80000003", ApplicationRoles.Ciudadano, "80000003");
            var worker = await CreateUserAsync(users, "operador", ApplicationRoles.OperadorMesaPartes);
            await CreateUserAsync(users, "mantenimiento", ApplicationRoles.OperadorMesaPartes, claim: new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoEscritura));
            await CreateUserAsync(users, "firmante", ApplicationRoles.Registrador);
            await CreateUserAsync(users, "administrador", ApplicationRoles.Administrador);

            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            db.Expedientes.AddRange(Expediente(Request, "ASIGNADO"), Expediente(Expired, "EXPIRADO"), Expediente(Unassigned, "SIN-VINCULO"),
                new Expediente { ExpedienteId = Correction, NumeroExpediente = "CORRECCION", CiudadanoId = "80000001", Estado = EstadoExpediente.Subsanacion },
                new Expediente { NumeroExpediente = "SIN-VINCULO-CIUDADANO", CiudadanoId = "80000003" });
            db.ActasRegistrales.Add(new ActaRegistral
            {
                ActaRegistralId = Record, ExpedienteId = Request, NumeroActa = "900", Anio = 2026, TitularPrincipal = PrivateName,
                DniTitularPrincipal = "80000100", RowVersion = Version, OcrEstado = EstadoOcr.Validado,
                DocumentoFuenteHash = new string('0', 64), DocumentoFuenteRef = "fixture"
            });
            await db.SaveChangesAsync();
            assignments.Values.Add((worker.Id, Request, DateTimeOffset.UtcNow.AddHours(1)));
            assignments.Values.Add((worker.Id, Expired, DateTimeOffset.UtcNow.AddHours(-1)));
            await app.StartAsync();
            address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        }

        public async Task DisposeAsync()
        {
            if (app is not null)
                await app.DisposeAsync();
        }

        internal HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = address };

        internal async Task<HttpClient> SignInAsync(string username, LoginProfile profile)
        {
            var client = Client();
            var login = await ReadFormAsync(client, $"/Cuenta/Login?profile={profile}");
            using var response = await PostAsync(client, "/Cuenta/Login", new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Token(login), ["UserName"] = username, ["Password"] = Password, ["Profile"] = profile.ToString()
            });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        internal static async Task<string> ReadFormAsync(HttpClient client, string path) => await client.GetStringAsync(path);

        internal static string Token(string page)
        {
            var match = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
            Assert.True(match.Success);
            return WebUtility.HtmlDecode(match.Groups[1].Value);
        }

        internal static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, Dictionary<string, string> fields)
        {
            using var body = new FormUrlEncodedContent(fields);
            return await client.PostAsync(path, body);
        }

        internal async Task<(int, int)> CountRecordsAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            return (await db.ActasRegistrales.CountAsync(), await db.Expedientes.CountAsync());
        }

        internal async Task<bool> HasActaAsync(string number)
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().ActasRegistrales.AnyAsync(x => x.NumeroActa == number);
        }

        internal async Task<string> GetNameAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return (await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().ActasRegistrales.FindAsync(Record))!.TitularPrincipal;
        }

        internal async Task<List<AuditoriaLog>> AuditAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<AuditoriaDbContext>().AuditoriaLogs.ToListAsync();
        }

        internal async Task RevokeMaintenanceAsync()
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await users.FindByNameAsync("mantenimiento"))!;
            Assert.True((await users.RemoveClaimAsync(user, new Claim(PortalPolicies.TipoPermiso, PortalPolicies.CatalogoEscritura))).Succeeded);
        }

        private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> users,
            string name, string role, string? dni = null, Claim? claim = null)
        {
            var user = new ApplicationUser { UserName = name, Dni = dni, Email = name + "@example.test" };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
            if (claim is not null)
                Assert.True((await users.AddClaimAsync(user, claim)).Succeeded);
            return user;
        }

        private static Expediente Expediente(Guid id, string number)
        {
            var expediente = new Expediente { ExpedienteId = id, NumeroExpediente = number, CiudadanoId = "80000001", Estado = EstadoExpediente.EnRevision };
            expediente.Pagos.Add(new PagoSat { ExpedienteId = id, Estado = EstadoPagoSat.Confirmada, IdempotencyKey = number, OrdenSatRef = number });
            return expediente;
        }

        private sealed class Assignments : IAssignedExpedientes
        {
            public List<(string Worker, Guid Record, DateTimeOffset Expires)> Values { get; } = [];

            public Task<IReadOnlyCollection<Guid>> GetActiveAsync(string workerId, CancellationToken cancellationToken) =>
                Task.FromResult<IReadOnlyCollection<Guid>>(Values
                    .Where(value => value.Worker == workerId && value.Expires > DateTimeOffset.UtcNow)
                    .Select(value => value.Record).ToArray());
        }

        private sealed class AuditInterceptor : SaveChangesInterceptor
        {
            public bool FailNext { get; set; }
            public bool FailCatalog { get; set; }

            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
                InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                if (FailCatalog && data.Context!.ChangeTracker.Entries<ActaRegistral>().Any(entry => entry.State == EntityState.Added))
                {
                    FailCatalog = false;
                    throw new DbUpdateException("fixture de fallo no relacionado con unicidad");
                }

                if (FailNext && data.Context!.ChangeTracker.Entries<AuditoriaLog>().Any(entry => entry.State == EntityState.Added))
                {
                    FailNext = false;
                    throw new DbUpdateException("fixture sensible");
                }
                return base.SavingChangesAsync(data, result, cancellationToken);
            }
        }

        private sealed class DiagnosticProvider : ILoggerProvider, ILogger
        {
            public TaskCompletionSource<string> Message { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public ILogger CreateLogger(string categoryName) => this;
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;
            public void Dispose() { }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                    return;
                var text = formatter(state, exception);
                if (text.StartsWith("Fallo de auditoría", StringComparison.Ordinal))
                    Message.TrySetResult(text);
            }
        }
    }
}
