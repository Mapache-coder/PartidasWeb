using Xunit;

namespace PartidasWeb.Tests;

public sealed class MvcSurfaceTests
{
    private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PartidasWeb"));

    [Fact]
    public void LayoutAndCitizenViewsExposeRequiredNavigation()
    {
        var layout = File.ReadAllText(Path.Combine(ProjectRoot, "Views", "Shared", "_Layout.cshtml"));
        Assert.Contains("lang=\"es\"", layout);
        Assert.Contains("MiPartida Digital", layout);
        var bootstrap = layout.IndexOf("~/lib/bootstrap/dist/css/bootstrap.min.css", StringComparison.Ordinal);
        var theme = layout.IndexOf("<script src=\"~/js/tema.js\" asp-append-version=\"true\"></script>", StringComparison.Ordinal);
        Assert.True(theme >= 0 && theme < bootstrap);
        Assert.DoesNotContain("bootswatch", layout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("_CabeceraPublica", layout);
        Assert.Contains("_CabeceraMunicipal", layout);
        Assert.Contains("_MenuMunicipal", layout);
        Assert.True(File.Exists(Path.Combine(ProjectRoot, "Views", "Shared", "_Alert.cshtml")));
    }

    [Fact]
    public void OperatorAndCitizenViewDirectoriesAreComplete()
    {
        var citizen = Path.Combine(ProjectRoot, "Views", "RegistroCivil");
        var operatorViews = Path.Combine(ProjectRoot, "Views", "MesaPartes");
        Assert.All(["Buscar.cshtml", "Solicitar.cshtml", "Seguimiento.cshtml", "Subsanacion.cshtml", "Alertas.cshtml"], file => Assert.True(File.Exists(Path.Combine(citizen, file)), file));
        Assert.All(["Bandeja.cshtml", "Validar.cshtml", "Ocr.cshtml", "Duplicidad.cshtml", "Observaciones.cshtml", "Reportes.cshtml"], file => Assert.True(File.Exists(Path.Combine(operatorViews, file)), file));
    }

    [Fact]
    public void CompleteViewsExposeRequiredResponsiveComponents()
    {
        var home = File.ReadAllText(Path.Combine(ProjectRoot, "Views", "Home", "Index.cshtml"));
        Assert.Contains("Inicio institucional", home);
        Assert.Contains("ExpedientesEnRevision", home);

        var operatorViews = Path.Combine(ProjectRoot, "Views", "MesaPartes");
        Assert.Contains("method=\"get\"", File.ReadAllText(Path.Combine(operatorViews, "Bandeja.cshtml")));
        Assert.Contains("asp-action=\"Revisar\"", File.ReadAllText(Path.Combine(operatorViews, "Duplicidad.cshtml")));
        Assert.Contains("Previsualización", File.ReadAllText(Path.Combine(operatorViews, "Ocr.cshtml")));
        Assert.DoesNotContain("Exportar", File.ReadAllText(Path.Combine(operatorViews, "Reportes.cshtml")));
    }

    [Fact]
    public void RegistrationCrudViewsExistAndProtectForms()
    {
        var directory = Path.Combine(ProjectRoot, "Views", "RegistroCivil");
        Assert.All(["Index.cshtml", "Create.cshtml", "Edit.cshtml", "Details.cshtml"], file => Assert.True(File.Exists(Path.Combine(directory, file)), file));
        Assert.Contains("asp-action=\"Create\"", File.ReadAllText(Path.Combine(directory, "Create.cshtml")));
        Assert.Contains("asp-action=\"Edit\"", File.ReadAllText(Path.Combine(directory, "Edit.cshtml")));
        Assert.DoesNotContain("TODO", Directory.EnumerateFiles(ProjectRoot, "*.cshtml", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .Where(content => content.Contains("TODO", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void AccountViewsAndIdentityMigrationExposeSecureEntryPoints()
    {
        var account = Path.Combine(ProjectRoot, "Views", "Cuenta");
        Assert.All(["Login.cshtml", "Register.cshtml", "ForgotPassword.cshtml", "ForgotPasswordConfirmation.cshtml"], file => Assert.True(File.Exists(Path.Combine(account, file)), file));
        var login = File.ReadAllText(Path.Combine(account, "Login.cshtml"));
        Assert.Contains("asp-action=\"Login\"", login);
        Assert.Contains("autocomplete=\"current-password\"", login);
        Assert.Contains("PersonalMunicipal", login);
        Assert.Contains("Ciudadano", login);
        Assert.Contains("asp-action=\"Register\"", login);
        Assert.Contains("asp-action=\"ForgotPassword\"", login);

        var actions = File.ReadAllText(Path.Combine(ProjectRoot, "Views", "Shared", "_AccionesPortal.cshtml"));
        Assert.Contains("Acceso ciudadano", actions);
        Assert.Contains("Acceso institucional", actions);
        Assert.Contains("Cerrar sesión", actions);
        Assert.Contains("asp-action=\"Logout\" method=\"post\"", actions);

        var migrations = Path.Combine(ProjectRoot, "Data", "IdentityMigrations");
        var initialMigration = Directory.EnumerateFiles(migrations, "*_IdentityInitial.cs").Single();
        var migrationContent = File.ReadAllText(initialMigration);
        Assert.Contains("AspNetUsers", migrationContent);
        Assert.DoesNotContain("DropTable", migrationContent[..migrationContent.IndexOf("protected override void Down", StringComparison.Ordinal)]);
    }
}
