using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using ZXing;
using ZXing.QrCode;

namespace PartidasWeb.Services;

public sealed class CertificacionOptions
{
    public const string Section = "Certificacion";
    public string? UrlPublicaBase { get; set; }

    public Uri? UrlVerificacion(string codigo)
    {
        if (!Uri.TryCreate(UrlPublicaBase?.TrimEnd('/') + "/", UriKind.Absolute, out var origin) ||
            (origin.Scheme != Uri.UriSchemeHttps && !(origin.Scheme == Uri.UriSchemeHttp && origin.IsLoopback)) ||
            origin.UserInfo.Length != 0 || origin.Query.Length != 0 || origin.Fragment.Length != 0)
            return null;
        return new Uri(origin, $"MesaPartes/Validar?codigo={codigo}");
    }
}

public sealed class PdfEmisionSimulada
{
    private const string UserUnit = "/UserUnit";
    public const string Leyenda = "FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL";
    private static readonly XSolidBrush VerdePetroleo = new(XColor.FromArgb(9, 79, 74));

    public MemoryStream Crear(Stream original, Uri url, DatosConstanciaPdf? constancia = null)
    {
        using var source = PdfReader.Open(original, PdfDocumentOpenMode.Import);
        if (source.PageCount == 0)
            throw new InvalidDataException("El original no contiene páginas.");
        using var result = new PdfDocument();
        result.Version = Math.Max(result.Version, source.Version);
        result.Info.Title = Leyenda;
        if (constancia is null)
            DibujarHistorica(result, result.AddPage(), url);

        foreach (var page in source.Pages)
        {
            var unidad = LeerUnidad(page);
            var copia = result.AddPage(page);
            CopiarCaja(copia, "/MediaBox", page.MediaBox);
            if (page.Elements.ContainsKey("/CropBox"))
                CopiarCaja(copia, "/CropBox", page.CropBox);
            if (unidad is { } escala)
            {
                result.Version = Math.Max(result.Version, 16);
                copia.Elements[UserUnit] = NumeroPdf(escala);
            }
        }
        if (constancia is not null)
            DibujarConstancia(result, source, url, constancia);

        var output = new MemoryStream();
        try
        {
            result.Save(output, closeStream: false);
            output.Position = 0;
            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    internal static bool ConservaUnidades(Stream original, Stream final, bool portadaHistorica)
    {
        using var source = PdfReader.Open(original, PdfDocumentOpenMode.Import);
        var unidades = source.Pages.Cast<PdfPage>().Select(LeerUnidad).ToArray();
        original.Position = 0;
        if (unidades.All(unidad => unidad is null))
            return true;
        using var copia = PdfReader.Open(final, PdfDocumentOpenMode.Import);
        if (copia.Version < 16 || copia.PageCount != source.PageCount + 1)
            return false;
        var inicio = portadaHistorica ? 1 : 0;
        for (var i = 0; i < unidades.Length; i++)
        {
            if (unidades[i] != LeerUnidad(copia.Pages[inicio + i]))
                return false;
        }
        return portadaHistorica || unidades.Length != 1 || unidades[0] == LeerUnidad(copia.Pages[1]);
    }

    private static double? LeerUnidad(PdfPage pagina)
    {
        if (!pagina.Elements.ContainsKey(UserUnit))
            return null;
        var valor = pagina.Elements[UserUnit];
        if (valor is PdfReference referencia)
            valor = referencia.Value;
        var unidad = valor switch
        {
            PdfInteger entero => entero.Value,
            PdfReal real => real.Value,
            PdfIntegerObject entero => entero.Value,
            PdfRealObject real => real.Value,
            _ => double.NaN
        };
        // Use the range supported by Acrobat for interoperable viewing and printing.
        if (!double.IsFinite(unidad) || unidad is < 1 or > 75000)
            throw new UnidadPaginaNoAdmitidaException();
        return unidad;
    }

    private static PdfLiteral NumeroPdf(double numero)
    {
        // PdfWriter rounds PdfReal and PdfRectangle. Keep the original precision without exponent notation.
        var texto = numero.ToString("R", CultureInfo.InvariantCulture);
        var separador = texto.IndexOf('E');
        if (separador < 0)
            return new PdfLiteral(texto);
        var exponente = int.Parse(texto.AsSpan(separador + 1), CultureInfo.InvariantCulture);
        var mantisa = texto[..separador].TrimStart('-').Replace(".", "");
        var posicion = exponente + 1;
        var magnitud = posicion <= 0 ? "0." + new string('0', -posicion) + mantisa :
            posicion < mantisa.Length ? mantisa.Insert(posicion, ".") : mantisa.PadRight(posicion, '0');
        return new PdfLiteral(numero < 0 ? "-" + magnitud : magnitud);
    }

    private static void CopiarCaja(PdfPage pagina, string clave, PdfRectangle caja) =>
        pagina.Elements[clave] = new PdfLiteral($"[{NumeroPdf(caja.X1).Value} {NumeroPdf(caja.Y1).Value} {NumeroPdf(caja.X2).Value} {NumeroPdf(caja.Y2).Value}]");

    private static void DibujarConstancia(PdfDocument documento, PdfDocument original, Uri url, DatosConstanciaPdf datos)
    {
        var pagina = documento.AddPage();
        pagina.Size = PdfSharp.PageSize.A4;
        if (original.PageCount == 1)
        {
            var primera = original.Pages[0];
            var girada = primera.Rotate % 180 != 0;
            pagina.Width = girada ? primera.Height : primera.Width;
            pagina.Height = girada ? primera.Width : primera.Height;
        }

        var escala = Math.Min(pagina.Width.Point / 612, pagina.Height.Point / 792);
        var margenX = (pagina.Width.Point - 612 * escala) / 2;
        var margenY = (pagina.Height.Point - 792 * escala) / 2;
        XRect Area(double x, double y, double ancho, double alto) =>
            new(margenX + x * escala, margenY + y * escala, ancho * escala, alto * escala);

        var titulo = FuenteConstancia.Fuente(23 * escala);
        var enlace = Area(44, 602, 145, 25);
        var etiqueta = FuenteConstancia.Fuente(12 * escala);
        var cuerpo = FuenteConstancia.Fuente(15 * escala);
        using (var lienzo = XGraphics.FromPdfPage(pagina))
        {
            lienzo.DrawRectangle(XBrushes.White, 0, 0, pagina.Width.Point, pagina.Height.Point);
            lienzo.DrawRectangle(VerdePetroleo, Area(44, 42, 524, 4));
            lienzo.DrawString("Municipalidad Provincial de Huamanga", etiqueta, VerdePetroleo, Area(44, 57, 524, 27), XStringFormats.CenterLeft);
            lienzo.DrawString("Constancia de emisión", titulo, VerdePetroleo, Area(44, 90, 524, 42), XStringFormats.CenterLeft);
            lienzo.DrawString("Firmante autorizado", etiqueta, VerdePetroleo, Area(44, 153, 524, 23), XStringFormats.CenterLeft);
            var palabraMasAncha = datos.IdentidadFirmante.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Max(palabra => lienzo.MeasureString(palabra, cuerpo).Width);
            var fuenteIdentidad = palabraMasAncha > 520 * escala
                ? FuenteConstancia.Fuente(cuerpo.Size * 520 * escala / palabraMasAncha) : cuerpo;
            new XTextFormatter(lienzo).DrawString(datos.IdentidadFirmante, fuenteIdentidad, XBrushes.Black, Area(44, 181, 524, 68));
            lienzo.DrawString("Aprobación de la firma simulada · hora peruana", etiqueta, VerdePetroleo,
                Area(44, 257, 524, 23), XStringFormats.CenterLeft);
            var aprobacion = HorarioPeruano.Local(datos.AprobadaUtc).ToString("dd/MM/yyyy HH:mm:ss 'UTC'zzz", CultureInfo.InvariantCulture);
            lienzo.DrawString(aprobacion, cuerpo, XBrushes.Black, Area(44, 282, 524, 25), XStringFormats.CenterLeft);
            lienzo.DrawString("Referencia de emisión", etiqueta, VerdePetroleo, Area(44, 321, 524, 23), XStringFormats.CenterLeft);
            lienzo.DrawString(datos.Referencia, cuerpo, XBrushes.Black, Area(44, 345, 524, 25), XStringFormats.CenterLeft);
            lienzo.DrawString("Consultar emisión", etiqueta, VerdePetroleo, enlace, XStringFormats.CenterLeft);
            lienzo.DrawRectangle(VerdePetroleo, Area(44, 666, 524, 2));
            new XTextFormatter(lienzo).DrawString(Leyenda, etiqueta, VerdePetroleo, Area(44, 684, 524, 49));
        }

        var cuadroQr = Area(44, 398, 196, 196);
        pagina.AddWebLink(new PdfRectangle(
            new XPoint(enlace.Left, pagina.Height.Point - enlace.Bottom),
            new XPoint(enlace.Right, pagina.Height.Point - enlace.Top)), url.AbsoluteUri);
        IncorporarQr(documento, pagina, url);
        var comando = FormattableString.Invariant($"q {cuadroQr.Width:0.###} 0 0 {cuadroQr.Height:0.###} {cuadroQr.X:0.###} {pagina.Height.Point - cuadroQr.Bottom:0.###} cm /QR Do Q\n");
        pagina.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(comando));
        if (original.PageCount == 1 && LeerUnidad(original.Pages[0]) is { } unidad)
        {
            pagina.Elements[UserUnit] = NumeroPdf(unidad);
            CopiarCaja(pagina, "/MediaBox", pagina.MediaBox);
        }
    }

    private static void IncorporarQr(PdfDocument result, PdfPage pagina, Uri url)
    {
        var qr = new QRCodeWriter().encode(url.AbsoluteUri, BarcodeFormat.QR_CODE, 196, 196);
        var pixels = new byte[qr.Width * qr.Height];
        for (var y = 0; y < qr.Height; y++)
        for (var x = 0; x < qr.Width; x++)
            pixels[y * qr.Width + x] = qr[x, y] ? (byte)0 : (byte)255;

        var image = new PdfDictionary(result);
        image.Elements.SetName("/Type", "/XObject");
        image.Elements.SetName("/Subtype", "/Image");
        image.Elements.SetName("/ColorSpace", "/DeviceGray");
        image.Elements.SetInteger("/Width", qr.Width);
        image.Elements.SetInteger("/Height", qr.Height);
        image.Elements.SetInteger("/BitsPerComponent", 8);
        image.CreateStream(pixels);
        result.Internals.AddObject(image);
        var recursos = pagina.Elements.GetDictionary("/Resources") ?? new PdfDictionary(result);
        var objetos = recursos.Elements.GetDictionary("/XObject") ?? new PdfDictionary(result);
        objetos.Elements["/QR"] = image.Reference!;
        recursos.Elements["/XObject"] = objetos;
        pagina.Elements["/Resources"] = recursos;
    }

    private static void DibujarHistorica(PdfDocument result, PdfPage cover, Uri url)
    {
        IncorporarQr(result, cover, url);
        // PDF Base 14 Helvetica uses WinAnsi here. No OS font or font download is required.
        var font = new PdfDictionary(result);
        font.Elements.SetName("/Type", "/Font");
        font.Elements.SetName("/Subtype", "/Type1");
        font.Elements.SetName("/BaseFont", "/Helvetica");
        font.Elements.SetName("/Encoding", "/WinAnsiEncoding");
        var fonts = new PdfDictionary(result);
        fonts.Elements["/F1"] = font;
        cover.Elements.GetDictionary("/Resources")!.Elements["/Font"] = fonts;
        var legend = Encoding.Latin1.GetBytes(Leyenda.Replace('—', '\u0097'));
        var commands = $"BT /F1 12 Tf 44 710 Td <{Convert.ToHexString(legend)}> Tj ET\nq 196 0 0 196 44 475 cm /QR Do Q\n";
        cover.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(commands));
    }
}

internal sealed class UnidadPaginaNoAdmitidaException : Exception;

public sealed record DatosConstanciaPdf(string IdentidadFirmante, DateTimeOffset AprobadaUtc, string Referencia);

internal sealed class FuenteConstancia : IFontResolver
{
    private const string Familia = "Noto Sans";
    private static readonly Lazy<bool> Configurada = new(() =>
    {
        GlobalFontSettings.FontResolver = new FuenteConstancia();
        return true;
    });

    internal static XFont Fuente(double puntos)
    {
        _ = Configurada.Value;
        return new XFont(Familia, puntos, XFontStyleEx.Regular, XPdfFontOptions.UnicodeDefault);
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
        string.Equals(familyName, Familia, StringComparison.OrdinalIgnoreCase) ? new FontResolverInfo(Familia) : null;

    public byte[]? GetFont(string faceName)
    {
        if (faceName != Familia)
            return null;
        using var font = typeof(FuenteConstancia).Assembly
            .GetManifestResourceStream("PartidasWeb.Recursos.Tipografia.NotoSans-Regular.ttf")
            ?? throw new InvalidOperationException("No se encontró la tipografía de certificación.");
        using var bytes = new MemoryStream();
        font.CopyTo(bytes);
        return bytes.ToArray();
    }
}
