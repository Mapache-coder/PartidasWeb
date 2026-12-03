using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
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
    public const string Leyenda = "FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL";
    private static readonly XSolidBrush VerdePetroleo = new(XColor.FromArgb(9, 79, 74));

    public MemoryStream Crear(Stream original, Uri url, DatosConstanciaPdf? constancia = null)
    {
        using var source = PdfReader.Open(original, PdfDocumentOpenMode.Import);
        if (source.PageCount == 0)
            throw new InvalidDataException("El original no contiene páginas.");
        using var result = new PdfDocument();
        result.Info.Title = Leyenda;
        if (constancia is null)
            DibujarHistorica(result, result.AddPage(), url);

        foreach (var page in source.Pages)
            result.AddPage(page);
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
            lienzo.DrawString("Consultar emisión", etiqueta, VerdePetroleo, Area(44, 602, 524, 25), XStringFormats.CenterLeft);
            lienzo.DrawRectangle(VerdePetroleo, Area(44, 666, 524, 2));
            new XTextFormatter(lienzo).DrawString(Leyenda, etiqueta, VerdePetroleo, Area(44, 684, 524, 49));
        }

        var cuadroQr = Area(44, 398, 196, 196);
        IncorporarQr(documento, pagina, url);
        var comando = FormattableString.Invariant($"q {cuadroQr.Width:0.###} 0 0 {cuadroQr.Height:0.###} {cuadroQr.X:0.###} {pagina.Height.Point - cuadroQr.Bottom:0.###} cm /QR Do Q\n");
        pagina.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(comando));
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
