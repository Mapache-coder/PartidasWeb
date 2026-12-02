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
}

public sealed class ApplicationUser : IdentityUser
{
    public string? NombreCompleto { get; set; }
    public string? Dni { get; set; }
}

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.NombreCompleto).HasMaxLength(200);
            entity.Property(user => user.Dni).HasMaxLength(20);
            entity.HasIndex(user => user.Dni).IsUnique().HasFilter("[Dni] IS NOT NULL");
        });
    }
}
