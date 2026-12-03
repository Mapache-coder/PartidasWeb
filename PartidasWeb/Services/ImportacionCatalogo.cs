using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using PartidasWeb.Data;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed record ResultadoFilaCatalogo(int Fila, string Estado, string Detalle);
public sealed record ResultadoImportacionCatalogo(IReadOnlyList<ResultadoFilaCatalogo> Filas, string? Confirmacion = null);

public sealed class ImportacionCatalogo(AuditoriaDbContext db, MvcWorkflowServices workflows, IServiceScopeFactory scopes,
    RegistryCatalogOptions options, IDataProtectionProvider protector)
{
    public const int LimiteHttp = 25 * 1024 * 1024;

    public static (byte[] Datos, string TipoContenido)? Plantilla(string formato) => formato switch
    {
        "csv" => (ArchivoCatalogo.PlantillaCsv(), "text/csv; charset=utf-8"),
        "xlsx" => (ArchivoCatalogo.PlantillaExcel(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
        _ => null
    };

    public async Task<ResultadoImportacionCatalogo> ProcesarAsync(IFormFile archivo, OperationContext operacion, string? confirmacion, CancellationToken ct)
    {
        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (extension is not (".csv" or ".xlsx") || archivo.Length <= 0 || archivo.Length > options.ImportMaxBytes ||
            string.IsNullOrEmpty(operacion.ActorId))
            throw new InvalidDataException("El formato o tamaño del archivo no está admitido.");

        await using var contenido = new MemoryStream((int)archivo.Length);
        await archivo.CopyToAsync(contenido, ct);
        if (contenido.Length > options.ImportMaxBytes)
            throw new InvalidDataException("El archivo supera el tamaño admitido.");
        var firma = $"{extension}:{Convert.ToHexString(SHA256.HashData(contenido.GetBuffer().AsSpan(0, (int)contenido.Length)))}";
        var lote = protector.CreateProtector("PartidasWeb.Catalogo.Importacion", operacion.ActorId).ToTimeLimitedDataProtector();
        HashSet<string>? filasAutorizadas = null;
        if (confirmacion is not null)
        {
            try
            {
                var prueba = lote.Unprotect(confirmacion).Split(';');
                if (prueba.Length != 2 || prueba[0] != firma)
                    throw new InvalidDataException("La confirmación corresponde a otro archivo.");
                filasAutorizadas = prueba[1].Split(',').ToHashSet(StringComparer.Ordinal);
            }
            catch (CryptographicException)
            {
                throw new InvalidDataException("La confirmación venció o no es válida.");
            }
        }

        List<string[]> filas;
        contenido.Position = 0;
        try
        {
            filas = ArchivoCatalogo.Leer(contenido, extension, options.ImportMaxRows, options.ImportMaxBytes);
        }
        catch (Exception e) when (e is XmlException or DecoderFallbackException or MalformedLineException or IOException && e is not InvalidDataException)
        {
            throw new InvalidDataException("No se pudo leer el archivo como una plantilla válida.");
        }
        if (filas.Count == 0 || !filas[0].SequenceEqual(ArchivoCatalogo.Columnas, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Las columnas deben coincidir con la plantilla.");

        var resultados = new List<ResultadoFilaCatalogo>(filas.Count - 1);
        var claves = new HashSet<(TipoActa, string, short)>();
        var nombresPorDni = new Dictionary<string, string>();
        foreach (var (celdas, indice) in filas.Skip(1).Select((celdas, indice) => (celdas, indice + 2)))
        {
            ct.ThrowIfCancellationRequested();
            var acta = Interpretar(celdas);
            var error = acta is null ? "Revisa las columnas, el tipo, los años y las celdas que comienzan con signos de fórmula." : CatalogoRegistral.Validar(acta);
            if (acta is null || error is not null)
            {
                resultados.Add(new(indice, "Inválida", error!));
                continue;
            }
            var clave = await RegistryKey.NormalizedNumberAsync(db, acta.NumeroActa, ct);
            if (!claves.Add((acta.TipoActa, clave, acta.Anio)) ||
                await RegistryKey.Find(db, acta.TipoActa, acta.NumeroActa, acta.Anio).AnyAsync(ct))
            {
                resultados.Add(new(indice, "Duplicada", "Se omite la clave repetida sin sobrescribir."));
                continue;
            }
            if (filasAutorizadas is not null && !filasAutorizadas.Contains(indice.ToString(CultureInfo.InvariantCulture)))
            {
                resultados.Add(new(indice, "Omitida", "La fila no fue validada como nueva. Vuelve a validar el archivo para incorporarla."));
                continue;
            }
            var advertencia1 = RegistrarNombre(nombresPorDni, acta.DniTitularPrincipal, acta.TitularPrincipal);
            var advertencia2 = RegistrarNombre(nombresPorDni, acta.DniTitularSecundario, acta.TitularSecundario);
            var posible = advertencia1 || advertencia2 || await workflows.HasPotentialMatchAsync(acta, ct);
            var detalle = posible ? "Revisar posible inconsistencia de identidad. Se conservan personas y actas distintas." : "";
            if (confirmacion is null)
            {
                resultados.Add(new(indice, "Válida", detalle));
                continue;
            }
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<MvcWorkflowServices>().CreateActaAsync(acta, ct, operacion, "ACTA_IMPORTADA");
                resultados.Add(new(indice, "Incorporada", detalle));
            }
            catch (ActaDuplicadaException)
            {
                resultados.Add(new(indice, "Duplicada", "La clave fue incorporada concurrentemente."));
            }
        }
        if (confirmacion is not null || !resultados.Any(x => x.Estado == "Válida"))
            return new(resultados);
        var elegibles = resultados.Where(x => x.Estado == "Válida").Select(x => x.Fila.ToString(CultureInfo.InvariantCulture));
        return new(resultados, lote.Protect(firma + ";" + string.Join(',', elegibles), TimeSpan.FromMinutes(20)));
    }

    private static bool RegistrarNombre(Dictionary<string, string> nombres, string? dni, string? nombre)
    {
        if (dni is null || nombre is null)
            return false;
        var normalizado = RegistryKey.NormalizeName(nombre);
        return !nombres.TryAdd(dni, normalizado) && nombres[dni] != normalizado;
    }

    private static ActaEditViewModel? Interpretar(string[] celdas)
    {
        if (celdas.Length != ArchivoCatalogo.Columnas.Length || celdas.Any(x => x.TrimStart() is { Length: > 0 } t && t[0] is '=' or '+' or '-' or '@'))
            return null;
        var columnas = celdas.Select(x => x.Trim()).ToArray();
        if (!Enum.TryParse<TipoActa>(columnas[0], true, out var tipo) || columnas[0].Length == 0 || !char.IsLetter(columnas[0][0]) ||
            !short.TryParse(columnas[2], NumberStyles.None, CultureInfo.InvariantCulture, out var anio) ||
            !short.TryParse(columnas[3] is "" ? "0" : columnas[3], NumberStyles.None, CultureInfo.InvariantCulture, out var anioHecho))
            return null;
        var visible = columnas[8].ToLowerInvariant() switch { "si" or "sí" or "true" or "1" => true, "no" or "false" or "0" => (bool?)false, _ => null };
        if (visible is null)
            return null;
        return new ActaEditViewModel
        {
            TipoActa = tipo, NumeroActa = columnas[1], Anio = anio, AnioHecho = columnas[3] == "" ? null : anioHecho,
            TitularPrincipal = columnas[4], DniTitularPrincipal = RegistryKey.NormalizeOptional(columnas[5]),
            TitularSecundario = columnas[6] == "" ? null : columnas[6], DniTitularSecundario = RegistryKey.NormalizeOptional(columnas[7]),
            VisibleEnConsulta = visible.Value
        };
    }
}
