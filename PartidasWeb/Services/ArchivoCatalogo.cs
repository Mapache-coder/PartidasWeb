using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace PartidasWeb.Services;

internal static class ArchivoCatalogo
{
    internal static readonly string[] Columnas =
        ["Tipo", "Numero", "AnioRegistral", "AnioHecho", "TitularPrincipal", "DniPrincipal", "TitularSecundario", "DniSecundario", "Visible"];
    private static readonly XNamespace Hoja = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relaciones = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace RelDocumento = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Contenido = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static List<string[]> Leer(Stream bytes, string extension, int filas, int maxBytes) =>
        extension == ".csv" ? LeerCsv(bytes, filas) : LeerExcel(bytes, filas, maxBytes);

    private static List<string[]> LeerCsv(Stream bytes, int maxFilas)
    {
        Span<byte> bom = stackalloc byte[3];
        if (bytes.Read(bom) != 3 || !bom.SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }))
            bytes.Position = 0;
        using var reader = new TextFieldParser(bytes, Utf8, detectEncoding: false, leaveOpen: true)
        {
            TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false
        };
        reader.SetDelimiters(",");
        var filas = new List<string[]>();
        while (!reader.EndOfData)
        {
            if (filas.Count > maxFilas)
                throw new InvalidDataException("El archivo supera el máximo de filas.");
            filas.Add(reader.ReadFields() ?? []);
        }
        return filas;
    }

    private static List<string[]> LeerExcel(Stream bytes, int maxFilas, int maxBytes)
    {
        using var zip = new ZipArchive(bytes, ZipArchiveMode.Read, leaveOpen: true);
        var maxExpandido = 4L * maxBytes;
        if (zip.Entries.Count > 128 || zip.Entries.Any(e => e.Length > maxExpandido) ||
            zip.Entries.Sum(e => e.Length) > maxExpandido ||
            zip.Entries.Select(e => e.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != zip.Entries.Count ||
            zip.Entries.Any(e => Path.GetExtension(e.FullName).Equals(".bin", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("El libro contiene partes o tamaños no admitidos.");

        var tipos = Xml(zip, "[Content_Types].xml", maxExpandido);
        if (tipos.Root?.Elements().Any(x => x.Attribute("ContentType")?.Value.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase) == true) == true)
            throw new InvalidDataException("El libro contiene macros.");
        var libro = Xml(zip, "xl/workbook.xml", maxExpandido);
        var hojas = libro.Descendants(Hoja + "sheet").Take(2).ToArray();
        if (hojas.Length != 1)
            throw new InvalidDataException("El libro debe incluir una sola hoja.");
        var relaciones = Xml(zip, "xl/_rels/workbook.xml.rels", maxExpandido);
        var hoja = relaciones.Root?.Elements(Relaciones + "Relationship").FirstOrDefault(x =>
            x.Attribute("Id")?.Value == hojas[0].Attribute(RelDocumento + "id")?.Value &&
            x.Attribute("Type")?.Value == $"{RelDocumento}/worksheet" && x.Attribute("TargetMode")?.Value is null or "Internal");
        var rutaHoja = hoja?.Attribute("Target")?.Value?.TrimStart('/');
        if (rutaHoja is null)
            throw new InvalidDataException("No se encontró la hoja de datos.");
        if (rutaHoja.StartsWith("worksheets/", StringComparison.Ordinal))
            rutaHoja = "xl/" + rutaHoja;
        if (!rutaHoja.StartsWith("xl/worksheets/", StringComparison.Ordinal) || rutaHoja.Contains("..", StringComparison.Ordinal))
            throw new InvalidDataException("La hoja tiene una referencia no admitida.");

        var compartidas = zip.GetEntry("xl/sharedStrings.xml") is null ? [] :
            Xml(zip, "xl/sharedStrings.xml", maxExpandido).Descendants(Hoja + "si").Select(Texto).ToArray();
        var documento = Xml(zip, rutaHoja, maxExpandido);
        if (documento.Descendants(Hoja + "f").Any())
            throw new InvalidDataException("El archivo contiene fórmulas.");
        var filas = new List<string[]>();
        var indices = new HashSet<int>();
        foreach (var fila in documento.Descendants(Hoja + "row"))
        {
            if (!int.TryParse(fila.Attribute("r")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var numeroFila) ||
                numeroFila is < 1 or > 1_048_576 || !indices.Add(numeroFila))
                throw new InvalidDataException("La hoja contiene un índice de fila inválido o duplicado.");

            var valores = new string[Columnas.Length];
            Array.Fill(valores, "");
            var columnas = new HashSet<int>();
            foreach (var celda in fila.Elements(Hoja + "c"))
            {
                var columna = ColumnaExcel(celda.Attribute("r")?.Value, numeroFila);
                if (!columnas.Add(columna))
                    throw new InvalidDataException("La hoja contiene una celda duplicada.");
                var valor = celda.Element(Hoja + "v")?.Value ?? "";
                var tipo = celda.Attribute("t")?.Value;
                if (tipo == "inlineStr")
                    valor = Texto(celda);
                if (valor.Length == 0)
                    continue;
                if (columna >= Columnas.Length)
                    throw new InvalidDataException("La hoja contiene datos fuera de las columnas de la plantilla.");
                if (tipo == "s")
                    valor = int.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var indice) &&
                        indice >= 0 && indice < compartidas.Length ? compartidas[indice]
                        : throw new InvalidDataException("La hoja tiene una referencia de texto inválida.");
                if (tipo == "e")
                    throw new InvalidDataException("La hoja contiene celdas con errores.");
                valores[columna] = valor;
            }
            if (!valores.Any(x => x.Length != 0))
                continue;
            if (filas.Count > maxFilas)
                throw new InvalidDataException("El archivo supera el máximo de filas.");
            filas.Add(valores);
        }
        return filas;
    }

    private static int ColumnaExcel(string? referencia, int fila)
    {
        var coordenada = referencia.AsSpan();
        var letras = 0;
        var columna = 0;
        while (letras < coordenada.Length && letras < 3 && coordenada[letras] is >= 'A' and <= 'Z')
        {
            columna = columna * 26 + coordenada[letras] - 'A' + 1;
            letras++;
        }
        var numero = coordenada[letras..];
        if (columna is < 1 or > 16_384 || numero.IsEmpty || numero[0] == '0' ||
            !int.TryParse(numero, NumberStyles.None, CultureInfo.InvariantCulture, out var filaCelda) || filaCelda != fila)
            throw new InvalidDataException("La hoja contiene una referencia de celda inválida para su fila.");
        return columna - 1;
    }

    private static string Texto(XElement nodo) => string.Concat(nodo.Descendants(Hoja + "t").Select(x => x.Value));

    private static XDocument Xml(ZipArchive zip, string ruta, long maximo)
    {
        var entrada = zip.GetEntry(ruta) ?? throw new InvalidDataException("El libro está incompleto.");
        using var stream = entrada.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = maximo
        });
        return XDocument.Load(reader);
    }

    internal static byte[] PlantillaCsv() => Utf8.GetBytes(string.Join(',', Columnas) + "\r\n");

    internal static byte[] PlantillaExcel()
    {
        using var salida = new MemoryStream();
        using (var zip = new ZipArchive(salida, ZipArchiveMode.Create, leaveOpen: true))
        {
            Escribir(zip, "[Content_Types].xml", new XElement(Contenido + "Types",
                new XElement(Contenido + "Default", new XAttribute("Extension", "rels"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(Contenido + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                TipoParte("/xl/workbook.xml", "spreadsheetml.sheet.main"), TipoParte("/xl/worksheets/sheet1.xml", "spreadsheetml.worksheet")));
            Escribir(zip, "_rels/.rels", Relacion("officeDocument", "xl/workbook.xml"));
            Escribir(zip, "xl/workbook.xml", new XElement(Hoja + "workbook", new XElement(Hoja + "sheets",
                new XElement(Hoja + "sheet", new XAttribute("name", "Actas"), new XAttribute("sheetId", 1), new XAttribute(RelDocumento + "id", "rId1")))));
            Escribir(zip, "xl/_rels/workbook.xml.rels", Relacion("worksheet", "worksheets/sheet1.xml"));
            var columnas = Columnas.Select((nombre, i) => new XElement(Hoja + "c", new XAttribute("r", $"{(char)('A' + i)}1"),
                new XAttribute("t", "inlineStr"), new XElement(Hoja + "is", new XElement(Hoja + "t", nombre))));
            Escribir(zip, "xl/worksheets/sheet1.xml", new XElement(Hoja + "worksheet",
                new XElement(Hoja + "sheetData", new XElement(Hoja + "row", new XAttribute("r", 1), columnas))));
        }
        return salida.ToArray();
    }

    private static XElement TipoParte(string ruta, string tipo) => new(Contenido + "Override",
        new XAttribute("PartName", ruta), new XAttribute("ContentType", $"application/vnd.openxmlformats-officedocument.{tipo}+xml"));

    private static XElement Relacion(string tipo, string destino) => new(Relaciones + "Relationships",
        new XElement(Relaciones + "Relationship", new XAttribute("Id", "rId1"),
            new XAttribute("Type", $"{RelDocumento}/{tipo}"), new XAttribute("Target", destino)));

    private static void Escribir(ZipArchive zip, string ruta, XElement elemento)
    {
        using var stream = zip.CreateEntry(ruta).Open();
        elemento.Save(stream);
    }
}
