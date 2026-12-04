using System.Net;
using PartidasWeb.Models;
using Xunit;
using Portal = PartidasWeb.Tests.SecurityWorkflowTests.Portal;

namespace PartidasWeb.Tests;

public sealed class RegistryParticipantFormTests
{
    [Fact]
    public async Task CreateAndEditLoadParticipantValidationAndKeepServerGuards()
    {
        await using var portal = new Portal();
        await portal.InitializeAsync();
        using var maintainer = await portal.SignInAsync("mantenimiento", LoginProfile.PersonalMunicipal);
        const string create = "/RegistroCivil/Create";
        const string number = "VER-MATRIMONIO";
        var page = await maintainer.GetStringAsync(create);
        AssertScriptOrder(page);

        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Portal.Token(page),
            ["TipoActa"] = "1", ["NumeroActa"] = number, ["Anio"] = "2026",
            ["TitularPrincipal"] = "Primer contrayente ficticio"
        };
        await AssertRejectedAsync(maintainer, create, fields, "El matrimonio requiere dos contrayentes");
        Assert.False(await portal.HasActaAsync(number));

        fields["TitularSecundario"] = "Segundo contrayente ficticio";
        using var created = await Portal.PostAsync(maintainer, create, fields);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        Assert.True(await portal.HasActaAsync(number));

        var details = created.Headers.Location!.OriginalString;
        var edit = details.Replace("/Details/", "/Edit/", StringComparison.Ordinal);
        var editPage = await maintainer.GetStringAsync(edit);
        AssertScriptOrder(editPage);
        fields["__RequestVerificationToken"] = Portal.Token(editPage);
        fields["ActaRegistralId"] = Portal.Field(editPage, "ActaRegistralId");
        fields["Motivo"] = "Verificación de datos ficticios";
        fields.Remove("TitularSecundario");
        await AssertRejectedAsync(maintainer, edit, fields, "El matrimonio requiere dos contrayentes");
        fields["TitularSecundario"] = "Segundo contrayente ficticio";
        fields["DniTitularPrincipal"] = "87770011";
        fields["DniTitularSecundario"] = "87770011";
        await AssertRejectedAsync(maintainer, edit, fields, "DNI distintos");
        foreach (var type in new[] { "0", "2" })
        {
            fields["TipoActa"] = type;
            await AssertRejectedAsync(maintainer, edit, fields, "admite un solo participante");
        }
        var unchanged = WebUtility.HtmlDecode(await maintainer.GetStringAsync(details));
        Assert.Contains("Segundo contrayente ficticio", unchanged);
    }

    private static void AssertScriptOrder(string page)
    {
        var jquery = page.IndexOf("/jquery/dist/jquery.min.js", StringComparison.Ordinal);
        var validation = page.IndexOf("/dist/jquery.validate.min.js", StringComparison.Ordinal);
        var unobtrusive = page.IndexOf("/dist/jquery.validate.unobtrusive.min.js", StringComparison.Ordinal);
        var participants = page.IndexOf("/js/tipo-partida.js", StringComparison.Ordinal);
        Assert.True(jquery >= 0 && jquery < validation && validation < unobtrusive && unobtrusive < participants);
    }

    private static async Task AssertRejectedAsync(HttpClient client, string path, Dictionary<string, string> fields, string message)
    {
        using var response = await Portal.PostAsync(client, path, fields);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(message, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }
}
