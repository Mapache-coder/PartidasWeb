using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;
using Xunit.Abstractions;

namespace PartidasWeb.Tests;

public sealed class IdentityLocalDbTests(ITestOutputHelper output)
{
    [LocalDbFact]
    public async Task IdentityMigrationPreservesHistoryAndSerializesRegistrationOtpAndRecovery()
    {
        const string server = @"(localdb)\MSSQLLocalDB";
        const string initial = "20261102030253_IdentityInitial";
        var name = $"PartidasWeb_IdentityTest_{Guid.NewGuid():N}";
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = server, InitialCatalog = "master", IntegratedSecurity = true, Encrypt = false, Pooling = false
        };
        await using var master = new SqlConnection(connection.ConnectionString);
        await master.OpenAsync();
        Assert.Equal(1, await ExecuteAsync(master, "SELECT CAST(SERVERPROPERTY('IsLocalDB') AS int)"));
        await ExecuteAsync(master, $"CREATE DATABASE [{name}]");
        try
        {
            connection.InitialCatalog = name;
            await using (var target = new SqlConnection(connection.ConnectionString))
            {
                await target.OpenAsync();
                Assert.Equal(server, target.DataSource, ignoreCase: true);
                Assert.Equal(name, target.Database);
            }
            output.WriteLine($"Instancia LocalDB comprobada: {server}; catálogo nuevo: {name}");

            var guard = new ChallengeWrites();
            var sessionGate = new SessionWriteGate();
            var mail = new Mailbox();
            var clock = new SecurityWorkflowTests.Portal.TestClock();
            await using var app = CreateApp();
            await using var restarted = CreateApp();

            await InScopeAsync(app.Services, async services =>
            {
                var identityDb = services.GetRequiredService<IdentityDbContext>();
                var migration = identityDb.GetService<IMigrator>();
                var audit = services.GetRequiredService<AuditoriaDbContext>();
                await audit.GetService<IMigrator>().MigrateAsync("20261101024712_InitialAuditoriaDb");
                await migration.MigrateAsync(initial);
                const string duplicateRows = """
                    INSERT INTO [AspNetUsers] ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [Dni],
                        [EmailConfirmed], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount])
                    VALUES ('legacy-1','legacy-1','LEGACY-1','legacy@example.test','LEGACY@EXAMPLE.TEST','99999992',0,0,0,1,0),
                           ('legacy-2','legacy-2','LEGACY-2','legacy@example.test','LEGACY@EXAMPLE.TEST',NULL,0,0,0,1,0)
                    """;
                await identityDb.Database.ExecuteSqlRawAsync(duplicateRows);
                var collision = await Assert.ThrowsAsync<SqlException>(() => migration.MigrateAsync());
                Assert.Equal(51000, collision.Number);
                Assert.Equal([initial], await identityDb.Database.GetAppliedMigrationsAsync());
                await identityDb.Database.ExecuteSqlRawAsync("UPDATE [AspNetUsers] SET [Email] = NULL, [NormalizedEmail] = NULL WHERE [Id] = 'legacy-2'");
                const string identityV2 = "20261202060821_CitizenIdentityV2";
                await migration.MigrateAsync(identityV2);
                Assert.Equal([initial, identityV2], await identityDb.Database.GetAppliedMigrationsAsync());
                await migration.MigrateAsync();
                Assert.Equal([initial, identityV2, "20261202065446_CitizenSessionInactivity", "20261203044255_MunicipalStaffV2",
                        "20261203203115_FunctionalClosureIdentityV2"],
                    await identityDb.Database.GetAppliedMigrationsAsync());
                Assert.Equal(["20261101024712_InitialAuditoriaDb"], await audit.Database.GetAppliedMigrationsAsync());
                Assert.Equal(2, await identityDb.Users.CountAsync());
                Assert.Empty(await identityDb.CitizenSessions.ToListAsync());
                Assert.Null((await identityDb.Users.FindAsync("legacy-1"))!.ReniecCheckedAt);
                var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
                Assert.True((await roles.CreateAsync(new IdentityRole(ApplicationRoles.Ciudadano))).Succeeded);
                return true;
            });

            var results = await Task.WhenAll(
                InScopeAsync(app.Services, s => Citizen(s).RegisterAsync(Form("first@example.test"), default)),
                InScopeAsync(app.Services, s => Citizen(s).RegisterAsync(Form("second@example.test"), default)));
            var registered = Assert.Single(results.OfType<ApplicationUser>());
            await InScopeAsync(app.Services, async s =>
            {
                var db = s.GetRequiredService<IdentityDbContext>();
                Assert.Equal(3, await db.Users.CountAsync());
                Assert.Equal(1, await db.UserRoles.CountAsync());
                await db.Database.ExecuteSqlRawAsync("""
                    INSERT INTO [AspNetUsers] ([Id], [EmailConfirmed], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled],
                        [AccessFailedCount], [NormalizedEmail])
                    VALUES ('legacy-3',0,0,0,0,0,NULL)
                    """);
                return true;
            });

            var confirm = await InScopeAsync(app.Services, async s => await Citizen(s).SendLinkAsync(await UserAsync(s),
                IdentityChallengePurpose.ConfirmEmail, "/Cuenta/ConfirmEmail", Guid.NewGuid(), default));
            Assert.Equal(IdentityFlowResult.Dispatched, confirm);
            var confirmationToken = mail.Token;
            Assert.Equal(IdentityFlowResult.Pending, await InScopeAsync(restarted.Services, async s =>
                await Citizen(s).SendLinkAsync(await UserAsync(s), IdentityChallengePurpose.ConfirmEmail,
                    "/Cuenta/ConfirmEmail", Guid.NewGuid(), default)));
            Assert.Equal(confirmationToken, mail.Token);
            var confirmations = await Task.WhenAll(
                InScopeAsync(app.Services, s => Citizen(s).ConsumeLinkAsync(confirmationToken, IdentityChallengePurpose.ConfirmEmail, null, default)),
                InScopeAsync(app.Services, s => Citizen(s).ConsumeLinkAsync(confirmationToken, IdentityChallengePurpose.ConfirmEmail, null, default)));
            Assert.Single(confirmations, confirmed => confirmed);

            guard.Arm(EntityState.Added);
            var starts = await Task.WhenAll(
                InScopeAsync(app.Services, async s => await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default)),
                InScopeAsync(app.Services, async s => await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default)));
            var first = Assert.Single(starts, attempt => attempt.Result == IdentityFlowResult.Dispatched);
            Assert.Single(starts, attempt => attempt.Result == IdentityFlowResult.Pending && attempt.Context is not null);
            var code = mail.Content;
            guard.Arm();
            var consumes = await Task.WhenAll(
                InScopeAsync(app.Services, s => Citizen(s).ConsumeOtpAsync(first.Context!, code, default)),
                InScopeAsync(app.Services, s => Citizen(s).ConsumeOtpAsync(first.Context!, code, default)));
            Assert.Single(consumes, result => result.User is not null);

            var next = await InScopeAsync(app.Services, async s => await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default));
            var nextCode = mail.Content;
            clock.Advance(TimeSpan.FromSeconds(60));
            guard.Arm();
            var consumption = InScopeAsync(app.Services, s => Citizen(s).ConsumeOtpAsync(next.Context!, nextCode, default));
            var resend = InScopeAsync(app.Services, s => Citizen(s).ResendOtpAsync(next.Context!, Guid.NewGuid(), default));
            await Task.WhenAll(consumption, resend);
            Assert.NotEqual(consumption.Result.User is not null, resend.Result.Result == IdentityFlowResult.Dispatched);

            var active = consumption.Result.User is not null
                ? (await InScopeAsync(app.Services, async s =>
                    await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default))).Context!
                : resend.Result.Context;
            var wrong = mail.Content == "000000" ? "111111" : "000000";
            for (var index = 0; index < 5; index++)
                Assert.Null((await InScopeAsync(app.Services, s => Citizen(s).ConsumeOtpAsync(active, wrong, default))).User);
            var blocked = await InScopeAsync(restarted.Services, async s =>
                await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default));
            Assert.Null(blocked.Context);
            var durableState = await InScopeAsync(restarted.Services, s =>
                s.GetRequiredService<IdentityDbContext>().IdentityChallenges.SingleAsync(row => row.Purpose == IdentityChallengePurpose.Login));
            Assert.Equal(0, durableState.AttemptsRemaining);
            Assert.Equal(clock.GetUtcNow().AddMinutes(15), durableState.BlockedUntil);
            clock.Advance(TimeSpan.FromMinutes(15));
            var reopened = await InScopeAsync(restarted.Services, async s =>
                await Citizen(s).StartOtpAsync(await UserAsync(s), null, Guid.NewGuid(), default));
            Assert.Equal(IdentityFlowResult.Dispatched, reopened.Result);
            Assert.NotEqual(active, reopened.Context);

            Assert.Equal(IdentityFlowResult.Dispatched, await InScopeAsync(app.Services, async s => await Citizen(s).SendLinkAsync(await UserAsync(s),
                IdentityChallengePurpose.ResetPassword, "/Cuenta/ResetPassword", Guid.NewGuid(), default)));
            var reset = mail.Token;
            Assert.Equal(IdentityFlowResult.Pending, await InScopeAsync(restarted.Services, async s =>
                await Citizen(s).SendLinkAsync(await UserAsync(s), IdentityChallengePurpose.ResetPassword,
                    "/Cuenta/ResetPassword", Guid.NewGuid(), default)));
            Assert.Equal(reset, mail.Token);
            var changes = await Task.WhenAll(
                InScopeAsync(app.Services, s => Citizen(s).ConsumeLinkAsync(reset, IdentityChallengePurpose.ResetPassword, "FicticiaNueva!123", default)),
                InScopeAsync(app.Services, s => Citizen(s).ConsumeLinkAsync(reset, IdentityChallengePurpose.ResetPassword, "FicticiaNueva!456", default)));
            Assert.Single(changes, changed => changed);
            Assert.NotEqual(registered.SecurityStamp, (await InScopeAsync(app.Services, UserAsync)).SecurityStamp);

            var emailOutcomes = await Task.WhenAll(
                InScopeAsync(app.Services, s => InsertEmailAsync(s, "mail-index-1", "caso@example.test")),
                InScopeAsync(app.Services, s => InsertEmailAsync(s, "mail-index-2", "CASO@example.test")));
            Assert.Single(emailOutcomes, inserted => inserted);

            var session = await InScopeAsync(app.Services, s => Sessions(s).CreateAsync(registered.Id, default));
            clock.Advance(TimeSpan.FromSeconds(3599));
            Assert.True(await InScopeAsync(restarted.Services, s => Sessions(s).IsActiveAsync(session, registered.Id, default)));
            sessionGate.Arm();
            var renewal = InScopeAsync(app.Services, s => Sessions(s).RecordActivityAsync(session, registered.Id, default));
            try
            {
                await sessionGate.Entered.WaitAsync(TimeSpan.FromSeconds(10));
                clock.Advance(TimeSpan.FromSeconds(1));
                Assert.False(await InScopeAsync(restarted.Services, s => Sessions(s).IsActiveAsync(session, registered.Id, default)));
            }
            finally
            {
                sessionGate.Release();
            }
            Assert.False(await renewal);
            Assert.False(await InScopeAsync(restarted.Services, s => Sessions(s).RecordActivityAsync(session, registered.Id, default)));
            var fresh = await InScopeAsync(restarted.Services, s => Sessions(s).CreateAsync(registered.Id, default));
            Assert.NotEqual(session, fresh);
            Assert.True(await InScopeAsync(app.Services, s => Sessions(s).IsActiveAsync(fresh, registered.Id, default)));

            Task<ApplicationUser> UserAsync(IServiceProvider services) => GetUserAsync(services, registered.Id);

            WebApplication CreateApp()
            {
                var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
                builder.Logging.ClearProviders();
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Enabled"] = "true", ["Provider"] = "Mailpit", ["Host"] = "localhost", ["Port"] = "1025",
                    ["Sender"] = "demo@example.test", ["PublicOrigin"] = "http://localhost"
                });
                builder.Services.AddDbContext<IdentityDbContext>(o => o.UseSqlServer(connection.ConnectionString,
                    sql => sql.MigrationsHistoryTable("__IdentityMigrationsHistory", "dbo")).AddInterceptors(guard, sessionGate));
                builder.Services.AddDbContext<AuditoriaDbContext>(o => o.UseSqlServer(connection.ConnectionString));
                builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
                builder.Services.AddV2Identity(builder.Configuration);
                builder.Services.AddSingleton<IIdentityMail>(mail);
                builder.Services.AddSingleton<TimeProvider>(clock);
                return builder.Build();
            }
        }
        finally
        {
            await ExecuteAsync(master, $"DROP DATABASE [{name}]");
        }
    }

    private static RegisterViewModel Form(string email) => new()
    {
        Dni = "99999991", FechaEmision = new(2020, 1, 15), Email = email,
        NombreCompleto = "Persona ficticia", Password = "Ficticio!123"
    };

    private static async Task<ApplicationUser> GetUserAsync(IServiceProvider services, string id) =>
        (await services.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(id))!;

    private static CitizenIdentity Citizen(IServiceProvider services) => services.GetRequiredService<CitizenIdentity>();
    private static CitizenSessionStore Sessions(IServiceProvider services) => services.GetRequiredService<CitizenSessionStore>();

    private static async Task<bool> InsertEmailAsync(IServiceProvider services, string id, string email)
    {
        var db = services.GetRequiredService<IdentityDbContext>();
        db.Users.Add(new ApplicationUser { Id = id, Email = email, NormalizedEmail = email.ToUpperInvariant() });
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }

    private static async Task<T> InScopeAsync<T>(IServiceProvider root, Func<IServiceProvider, Task<T>> operation)
    {
        await using var scope = root.CreateAsyncScope();
        return await operation(scope.ServiceProvider);
    }

    private static async Task<object?> ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync();
    }

    private sealed class Mailbox : IIdentityMail
    {
        internal string Content { get; private set; } = "";
        internal string Token => new Uri(Content).Fragment["#token=".Length..];

        public Task<IdentityMailResult> SendAsync(string recipient, IdentityChallengePurpose purpose, string content, Guid correlation,
            CancellationToken cancellationToken)
        {
            Content = content;
            return Task.FromResult(IdentityMailResult.Accepted);
        }
    }

    private sealed class ChallengeWrites : SaveChangesInterceptor
    {
        private TaskCompletionSource? gate;
        private int arrivals;
        private EntityState targetState;

        internal void Arm(EntityState state = EntityState.Modified)
        {
            targetState = state;
            arrivals = 0;
            gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (gate is not { } active || !data.Context!.ChangeTracker.Entries<IdentityChallenge>()
                .Any(entry => entry.State == targetState && entry.Entity.Purpose == IdentityChallengePurpose.Login))
                return result;
            if (Interlocked.Increment(ref arrivals) == 2)
            {
                gate = null;
                active.SetResult();
            }
            await active.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }

    private sealed class SessionWriteGate : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool armed;

        internal Task Entered => entered.Task;
        internal void Arm() => armed = true;
        internal void Release() => released.TrySetResult();

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (armed && data.Context!.ChangeTracker.Entries<CitizenSession>().Any(entry => entry.State == EntityState.Modified))
            {
                entered.TrySetResult();
                await released.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            }
            return result;
        }
    }

    private sealed class LocalDbFactAttribute : FactAttribute
    {
        public LocalDbFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("PARTIDAS_RUN_LOCALDB_IDENTITY_TEST") != "1")
                Skip = "Crea un catálogo desechable exclusivamente en LocalDB.";
        }
    }
}
