using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

internal static class RegistryKey
{
    internal static string Normalize(string value) => value.Trim().ToUpperInvariant();
    internal static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : Normalize(value);
    internal static string NormalizeName(string value) =>
        string.Join(' ', Normalize(value).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    internal static IQueryable<ActaRegistral> Find(AuditoriaDbContext db, TipoActa tipo, string numero, short anio)
    {
        var key = Normalize(numero);
        var query = db.ActasRegistrales.AsNoTracking().Where(x => x.TipoActa == tipo && x.Anio == anio);
        return db.Database.IsRelational()
            ? query.Where(x => EF.Property<string>(x, "NumeroActaNormalizado") == key)
            : query.Where(x => x.NumeroActa.Trim().ToUpper() == key);
    }

    internal static Task<bool> HasPotentialMatchAsync(AuditoriaDbContext db, ActaRegistral acta, CancellationToken cancellationToken)
    {
        var titular = NormalizeName(acta.TitularPrincipal);
        var segundo = NormalizeOptional(acta.TitularSecundario) is { } name ? NormalizeName(name) : null;
        var dni = NormalizeOptional(acta.DniTitularPrincipal);
        var segundoDni = NormalizeOptional(acta.DniTitularSecundario);
        return db.ActasRegistrales.AsNoTracking().AnyAsync(x => x.ActaRegistralId != acta.ActaRegistralId &&
            (x.TitularPrincipal.Trim().ToUpper() == titular ||
             x.TitularSecundario != null && x.TitularSecundario.Trim().ToUpper() == titular ||
             segundo != null && (x.TitularPrincipal.Trim().ToUpper() == segundo ||
                 x.TitularSecundario != null && x.TitularSecundario.Trim().ToUpper() == segundo) ||
             dni != null && (x.DniTitularPrincipal == dni || x.DniTitularSecundario == dni) ||
             segundoDni != null && (x.DniTitularPrincipal == segundoDni || x.DniTitularSecundario == segundoDni)),
            cancellationToken);
    }
}
