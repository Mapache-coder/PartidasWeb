using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PartidasWeb.Data;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class IdentityIntegrationTests
{
    [Fact]
    public async Task CitizenCanSignInAndInvalidPasswordIsRejected()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddDbContext<IdentityDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<IdentityDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        await using var provider = services.BuildServiceProvider();
        var context = provider.GetRequiredService<IdentityDbContext>();
        await context.Database.EnsureCreatedAsync();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        await roleManager.CreateAsync(new IdentityRole(ApplicationRoles.Ciudadano));
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "70000000", Email = "ciudadano@example.test", Dni = "70000000" };
        Assert.True((await userManager.CreateAsync(user, "Seguro!123")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, ApplicationRoles.Ciudadano)).Succeeded);

        var httpContext = new DefaultHttpContext { RequestServices = provider };
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;
        var signInManager = provider.GetRequiredService<SignInManager<ApplicationUser>>();
        var valid = await signInManager.PasswordSignInAsync(user, "Seguro!123", false, false);
        var invalid = await signInManager.PasswordSignInAsync(user, "Incorrecta!123", false, false);

        Assert.True(valid.Succeeded);
        Assert.False(invalid.Succeeded);
    }
}
