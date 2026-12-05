using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public interface IReniecSimulator
{
    bool Matches(string dni, DateOnly issuedOn);
}

public sealed class DevelopmentReniecSimulator(IHostEnvironment environment) : IReniecSimulator
{
    private static readonly IReadOnlyDictionary<string, DateOnly> Fixtures = new Dictionary<string, DateOnly>
    {
        ["99999991"] = new(2020, 1, 15),
        ["99999992"] = new(2021, 2, 16)
    };

    public bool Matches(string dni, DateOnly issuedOn) =>
        environment.IsDevelopment() && Fixtures.TryGetValue(dni, out var expected) && expected == issuedOn;
}

public enum IdentityFlowResult { Rejected, Pending, Dispatched, DeliveryUncertain, DeliveryFailed, OtpBlocked }

public sealed class CitizenIdentity(
    IdentityDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    IReniecSimulator reniec,
    IIdentityMail mail,
    IOptions<IdentityMailOptions> options,
    IDataProtectionProvider protection,
    TimeProvider clock)
{
    public const string ProfileClaim = "partidasweb:access-profile";
    public const string CitizenProfile = "citizen-otp";
    public const string InstitutionalProfile = "institutional";
    internal const int MaxAttempts = 5;
    internal static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromHours(24);
    internal static readonly TimeSpan RecoveryLifetime = TimeSpan.FromMinutes(30);
    internal static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);
    internal static readonly TimeSpan OtpResendInterval = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan LinkResendInterval = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan OtpBlockDuration = TimeSpan.FromMinutes(15);
    private readonly IDataProtector loginContext = protection.CreateProtector("MiPartida.V2.LoginContext");

    public bool Enabled => options.Value.Enabled;

    public static bool CanUseCitizenAccount(ApplicationUser user) => user.EmailConfirmed
        && user.ReniecCheckedAt.HasValue && IsDni(user.Dni)
        && !string.IsNullOrWhiteSpace(user.Email) && !string.IsNullOrWhiteSpace(user.NormalizedEmail)
        && !string.IsNullOrWhiteSpace(user.SecurityStamp);

    public static bool IsDni(string? dni) => dni is { Length: 8 } && dni.All(char.IsAsciiDigit);

    public async Task<ApplicationUser?> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!Enabled || model.FechaEmision is not { } date || !reniec.Matches(model.Dni, date))
            return null;

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        var user = new ApplicationUser
        {
            UserName = model.Dni,
            Dni = model.Dni,
            Email = model.Email,
            NombreCompleto = model.NombreCompleto,
            ReniecCheckedAt = clock.GetUtcNow()
        };
        try
        {
            if (!await roles.RoleExistsAsync(ApplicationRoles.Ciudadano)
                && !(await roles.CreateAsync(new IdentityRole(ApplicationRoles.Ciudadano))).Succeeded)
                return null;
            if (!(await users.CreateAsync(user, model.Password)).Succeeded
                || !(await users.AddToRoleAsync(user, ApplicationRoles.Ciudadano)).Succeeded)
                return null;
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
            return user;
        }
        catch (Exception error) when (IsConflict(error))
        {
            return null;
        }
    }

    public async Task<(string? Context, IdentityFlowResult Result)> StartOtpAsync(
        ApplicationUser user, string? returnUrl, Guid correlation, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var row = await FindAsync(user, IdentityChallengePurpose.Login, cancellationToken);
        if (row?.BlockedUntil > now)
            return (null, IdentityFlowResult.OtpBlocked);
        if (row is { Consumed: false, AttemptsRemaining: > 0 } && IsCurrent(row, user))
            return (CreateContext(row, returnUrl), IdentityFlowResult.Pending);

        row ??= Create(user, IdentityChallengePurpose.Login);
        row.FlowId = Guid.NewGuid();
        row.SecurityStamp = user.SecurityStamp!;
        row.NormalizedEmail = user.NormalizedEmail!;
        row.AttemptsRemaining = MaxAttempts;
        row.BlockedUntil = null;
        row.Consumed = false;
        var result = await RotateOtpAsync(row, user.Email!, correlation, cancellationToken);
        if (result != IdentityFlowResult.Rejected)
            return (CreateContext(row, returnUrl), result);

        db.Entry(row).State = EntityState.Detached;
        var concurrent = await FindAsync(user, IdentityChallengePurpose.Login, cancellationToken);
        return concurrent is { Consumed: false, AttemptsRemaining: > 0 } && IsCurrent(concurrent, user)
            ? (CreateContext(concurrent, returnUrl), IdentityFlowResult.Pending)
            : (null, IdentityFlowResult.Rejected);
    }

    public async Task<bool> VerifyLegacyAccountAsync(ApplicationUser user, DateOnly? issuedOn)
    {
        if (!Enabled || user.ReniecCheckedAt.HasValue || user.Email is null ||
            !IsDni(user.Dni) || issuedOn is not { } date || !reniec.Matches(user.Dni!, date))
            return false;

        user.ReniecCheckedAt = clock.GetUtcNow();
        user.EmailConfirmed = false;
        return (await users.UpdateSecurityStampAsync(user)).Succeeded;
    }

    public async Task<(string Context, IdentityFlowResult Result)> ResendOtpAsync(
        string context, Guid correlation, CancellationToken cancellationToken)
    {
        var (row, user, returnUrl) = await ResolveOtpAsync(context, cancellationToken);
        if (row is null || user is null || row.AttemptsRemaining <= 0 ||
            clock.GetUtcNow() - row.SentAt < OtpResendInterval)
            return (context, IdentityFlowResult.Rejected);
        var outcome = await RotateOtpAsync(row, user.Email!, correlation, cancellationToken);
        return (outcome == IdentityFlowResult.Rejected ? context : CreateContext(row, returnUrl), outcome);
    }

    public async Task<(ApplicationUser? User, string? ReturnUrl, bool Blocked)> ConsumeOtpAsync(string context, string code,
        CancellationToken cancellationToken)
    {
        var (row, user, returnUrl) = await ResolveOtpAsync(context, cancellationToken);
        if (row is null || user is null || row.AttemptsRemaining <= 0 || clock.GetUtcNow() >= row.ExpiresAt)
            return (null, null, false);

        var expected = Unprotect(CodeProtector(row), row.ProtectedCode!);
        var valid = expected is not null && code.Length == 6 && CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(code), System.Text.Encoding.ASCII.GetBytes(expected));
        row.AttemptsRemaining--;
        row.Consumed = valid;
        if (!valid && row.AttemptsRemaining == 0)
            row.BlockedUntil = clock.GetUtcNow() + OtpBlockDuration;
        if (valid || row.AttemptsRemaining == 0)
            row.ProtectedCode = null;
        row.Revision = Guid.NewGuid();
        if (!await SaveAsync(cancellationToken))
            return (null, null, false);
        if (!valid)
            return (null, null, row.AttemptsRemaining == 0);

        // Re-read after the committed consume, including any concurrent password change.
        await db.Entry(user).ReloadAsync(cancellationToken);
        return await EligibleAsync(user) && IsCurrent(row, user) ? (user, returnUrl, false) : (null, null, false);
    }

    public async Task<IdentityFlowResult> SendLinkAsync(ApplicationUser? user, IdentityChallengePurpose purpose,
        string actionPath, Guid correlation, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var lifetime = purpose == IdentityChallengePurpose.ConfirmEmail ? ConfirmationLifetime : RecoveryLifetime;
        if (!Enabled || user?.Email is null || user.NormalizedEmail is null || user.SecurityStamp is null ||
            !user.ReniecCheckedAt.HasValue || !await users.IsInRoleAsync(user, ApplicationRoles.Ciudadano) ||
            user.EmailConfirmed != (purpose == IdentityChallengePurpose.ResetPassword))
            return IdentityFlowResult.Pending;

        var row = await FindAsync(user, purpose, cancellationToken);
        var now = clock.GetUtcNow();
        if (row is not null && now - row.SentAt < LinkResendInterval)
            return IdentityFlowResult.Pending;

        row ??= Create(user, purpose);
        row.FlowId = Guid.NewGuid();
        row.Revision = Guid.NewGuid();
        row.SecurityStamp = user.SecurityStamp;
        row.NormalizedEmail = user.NormalizedEmail;
        row.Consumed = false;
        row.ExpiresAt = now + lifetime;
        row.SentAt = now;
        var token = purpose == IdentityChallengePurpose.ConfirmEmail
            ? await users.GenerateEmailConfirmationTokenAsync(user)
            : await users.GeneratePasswordResetTokenAsync(user);
        var envelope = LinkProtector(purpose).Protect($"{row.FlowId:N}\n{token}");
        if (!await SaveAsync(cancellationToken))
            return IdentityFlowResult.Pending;

        var link = new UriBuilder(new Uri(new Uri(settings.PublicOrigin), actionPath)) { Fragment = "token=" + envelope }.Uri.AbsoluteUri;
        return await DeliverAsync(user.Email, purpose, link, correlation, cancellationToken);
    }

    public async Task<bool> ConsumeLinkAsync(string envelope, IdentityChallengePurpose purpose, string? password,
        CancellationToken cancellationToken)
    {
        var data = Unprotect(LinkProtector(purpose), envelope)?.Split('\n', 2);
        if (!Enabled || data is not { Length: 2 } || !Guid.TryParseExact(data[0], "N", out var flow))
            return false;

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        var row = await db.IdentityChallenges.SingleOrDefaultAsync(x => x.FlowId == flow && x.Purpose == purpose, cancellationToken);
        if (row is null || row.Consumed || clock.GetUtcNow() >= row.ExpiresAt)
            return false;
        var user = await users.FindByIdAsync(row.UserId);
        if (user is null || !IsCurrent(row, user) || !user.ReniecCheckedAt.HasValue ||
            !await users.IsInRoleAsync(user, ApplicationRoles.Ciudadano) ||
            user.EmailConfirmed != (purpose == IdentityChallengePurpose.ResetPassword))
            return false;

        try
        {
            var result = purpose == IdentityChallengePurpose.ConfirmEmail
                ? await users.ConfirmEmailAsync(user, data[1])
                : await users.ResetPasswordAsync(user, data[1], password!);
            if (!result.Succeeded)
                return false;

            row.Consumed = true;
            row.Revision = Guid.NewGuid();
            if (!await SaveAsync(cancellationToken))
                return false;
            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (Exception error) when (IsConflict(error))
        {
            return false;
        }
    }

    private async Task<(IdentityChallenge? Row, ApplicationUser? User, string? ReturnUrl)> ResolveOtpAsync(
        string context, CancellationToken cancellationToken)
    {
        var data = Unprotect(loginContext, context)?.Split('\n', 3);
        if (!Enabled || data is not { Length: 3 } || !Guid.TryParseExact(data[0], "N", out var flow) ||
            !long.TryParse(data[1], NumberStyles.None, CultureInfo.InvariantCulture, out var expires) ||
            clock.GetUtcNow().UtcTicks >= expires)
            return (null, null, null);

        var row = await db.IdentityChallenges.SingleOrDefaultAsync(x => x.FlowId == flow
            && x.Purpose == IdentityChallengePurpose.Login, cancellationToken);
        if (row is null || row.Consumed)
            return (null, null, null);
        var user = await users.FindByIdAsync(row.UserId);
        return user is not null && IsCurrent(row, user) && await EligibleAsync(user)
            ? (row, user, data[2]) : (null, null, null);
    }

    private async Task<bool> EligibleAsync(ApplicationUser user) => CanUseCitizenAccount(user)
        && !await users.IsLockedOutAsync(user) && await users.IsInRoleAsync(user, ApplicationRoles.Ciudadano);

    private Task<IdentityChallenge?> FindAsync(ApplicationUser user, IdentityChallengePurpose purpose,
        CancellationToken cancellationToken) =>
        db.IdentityChallenges.SingleOrDefaultAsync(row => row.UserId == user.Id && row.Purpose == purpose, cancellationToken);

    private IdentityChallenge Create(ApplicationUser user, IdentityChallengePurpose purpose)
    {
        var row = new IdentityChallenge { UserId = user.Id, Purpose = purpose, SecurityStamp = user.SecurityStamp!, NormalizedEmail = user.NormalizedEmail! };
        db.IdentityChallenges.Add(row);
        return row;
    }

    private async Task<IdentityFlowResult> RotateOtpAsync(IdentityChallenge row, string email, Guid correlation,
        CancellationToken cancellationToken)
    {
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        // Keep the verifier bound to the flow. Never resend the previous code.
        var protector = CodeProtector(row);
        var previousCode = row.ProtectedCode is null ? null : Unprotect(protector, row.ProtectedCode);
        while (code == previousCode)
            code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        row.ProtectedCode = protector.Protect(code);
        row.SentAt = clock.GetUtcNow();
        row.ExpiresAt = row.SentAt + OtpLifetime;
        row.Revision = Guid.NewGuid();
        return await SaveAsync(cancellationToken)
            ? await DeliverAsync(email, row.Purpose, code, correlation, cancellationToken)
            : IdentityFlowResult.Rejected;
    }

    private async Task<IdentityFlowResult> DeliverAsync(string email, IdentityChallengePurpose purpose, string content,
        Guid correlation, CancellationToken cancellationToken) =>
        (await mail.SendAsync(email, purpose, content, correlation, cancellationToken)) switch
        {
            IdentityMailResult.Accepted => IdentityFlowResult.Dispatched,
            IdentityMailResult.Failed => IdentityFlowResult.DeliveryFailed,
            _ => IdentityFlowResult.DeliveryUncertain
        };

    private async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception error) when (IsConflict(error))
        {
            return false;
        }
    }

    private string CreateContext(IdentityChallenge row, string? returnUrl) =>
        loginContext.Protect(FormattableString.Invariant($"{row.FlowId:N}\n{(clock.GetUtcNow() + OtpLifetime).UtcTicks}\n{returnUrl}"));

    private IDataProtector CodeProtector(IdentityChallenge row) =>
        protection.CreateProtector("MiPartida.V2.OTP", row.FlowId.ToString("N"));

    private IDataProtector LinkProtector(IdentityChallengePurpose purpose) =>
        protection.CreateProtector("MiPartida.V2.AccountLink", purpose.ToString());

    private static string? Unprotect(IDataProtector protector, string value)
    {
        try { return protector.Unprotect(value); }
        catch (Exception error) when (error is CryptographicException or FormatException) { return null; }
    }

    private static bool IsCurrent(IdentityChallenge row, ApplicationUser user) =>
        row.SecurityStamp == user.SecurityStamp && row.NormalizedEmail == user.NormalizedEmail;

    private static bool IsConflict(Exception error) => error is DbUpdateConcurrencyException
        or DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 1205 } }
        or InvalidOperationException { InnerException: DbUpdateException { InnerException: SqlException { Number: 1205 } } }
        or InvalidOperationException { InnerException: SqlException { Number: 1205 } }
        or SqlException { Number: 1205 };
}
