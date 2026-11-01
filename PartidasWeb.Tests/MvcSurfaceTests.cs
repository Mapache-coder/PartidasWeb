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
}
