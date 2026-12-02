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
        Assert.Contains("bootswatch@5.3.3", layout);
        Assert.Contains("RegistroCivil", layout);
        Assert.Contains("MesaPartes", layout);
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
        Assert.Contains("Sistema de Registro Civil", home);
        Assert.Contains("bootswatch", File.ReadAllText(Path.Combine(ProjectRoot, "Views", "Shared", "_Layout.cshtml")));
        Assert.Contains("ExpedientesEnRevision", home);

        var operatorViews = Path.Combine(ProjectRoot, "Views", "MesaPartes");
        Assert.Contains("method=\"get\"", File.ReadAllText(Path.Combine(operatorViews, "Bandeja.cshtml")));
        Assert.Contains("asp-action=\"Validar\"", File.ReadAllText(Path.Combine(operatorViews, "Duplicidad.cshtml")));
        Assert.Contains("Previsualización", File.ReadAllText(Path.Combine(operatorViews, "Ocr.cshtml")));
        Assert.Contains("Exportaciones", File.ReadAllText(Path.Combine(operatorViews, "Reportes.cshtml")));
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

        var layout = File.ReadAllText(Path.Combine(ProjectRoot, "Views", "Shared", "_Layout.cshtml"));
        Assert.Contains("Acceso Ciudadano", layout);
        Assert.Contains("Acceso Institucional / Intranet", layout);
        Assert.Contains("Cerrar sesión", layout);
        Assert.Contains("Cuenta", layout);

        var migrations = Path.Combine(ProjectRoot, "Data", "IdentityMigrations");
        var initialMigration = Directory.EnumerateFiles(migrations, "*_IdentityInitial.cs").Single();
        var migrationContent = File.ReadAllText(initialMigration);
        Assert.Contains("AspNetUsers", migrationContent);
        Assert.DoesNotContain("DropTable", migrationContent[..migrationContent.IndexOf("protected override void Down", StringComparison.Ordinal)]);
    }
}
