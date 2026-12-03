using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace PartidasWeb.Data;

public static class ApplicationRoles
{
    public const string Ciudadano = "Ciudadano";
    public const string OperadorMesaPartes = "OperadorMesaPartes";
    public const string Registrador = "Registrador";
    public const string Administrador = "Administrador";
    public const string CajeroSat = "CajeroSat";
}

public sealed class ApplicationUser : IdentityUser
{
    public string? NombreCompleto { get; set; }
    public string? Dni { get; set; }
    public DateTimeOffset? ReniecCheckedAt { get; set; }
    public bool MunicipalDeshabilitado { get; set; }
    public bool ActivacionMunicipalPendiente { get; set; }
    public bool PersonalMunicipalGestionado { get; set; }
}

public enum IdentityChallengePurpose
{
    Login,
    ConfirmEmail,
    ResetPassword,
    ChangeEmail,
    EmailChanged
}

public sealed class IdentityChallenge
{
    public required string UserId { get; set; }
    public IdentityChallengePurpose Purpose { get; set; }
    public Guid FlowId { get; set; }
    public Guid Revision { get; set; }
    public required string SecurityStamp { get; set; }
    public required string NormalizedEmail { get; set; }
    public string? ProtectedCode { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public int AttemptsRemaining { get; set; }
    public DateTimeOffset? BlockedUntil { get; set; }
    public bool Consumed { get; set; }
}

public sealed class CitizenSession
{
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }
    public bool Municipal { get; set; }
}

public sealed class CitizenEmailDispatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string UserId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public Guid Correlation { get; set; }
    public string? PreviousAddressProtected { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptUtc { get; set; }
    public Guid? Lease { get; set; }
}

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<IdentityChallenge> IdentityChallenges => Set<IdentityChallenge>();
    public DbSet<CitizenSession> CitizenSessions => Set<CitizenSession>();
    public DbSet<CitizenEmailDispatch> CitizenEmailDispatches => Set<CitizenEmailDispatch>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.NombreCompleto).HasMaxLength(200);
            entity.Property(user => user.Dni).HasMaxLength(20);
            entity.HasIndex(user => user.Dni).IsUnique().HasFilter("[Dni] IS NOT NULL");
            entity.HasIndex(user => user.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        });
        builder.Entity<IdentityChallenge>(entity =>
        {
            entity.HasKey(challenge => new { challenge.UserId, challenge.Purpose });
            entity.Property(challenge => challenge.Revision).IsConcurrencyToken();
            entity.Property(challenge => challenge.SecurityStamp).HasMaxLength(256);
            entity.Property(challenge => challenge.NormalizedEmail).HasMaxLength(256);
            entity.HasIndex(challenge => challenge.FlowId).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(challenge => challenge.UserId);
        });
        builder.Entity<CitizenSession>(entity =>
        {
            entity.Property(session => session.LastActivityAt).IsConcurrencyToken();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(session => session.UserId);
        });
        builder.Entity<CitizenEmailDispatch>(entity =>
        {
            entity.HasIndex(x => new { x.UserId, x.CreatedUtc });
            entity.HasIndex(x => x.NextAttemptUtc);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        });
    }
}
