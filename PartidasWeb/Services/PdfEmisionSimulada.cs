using System.Text;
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

    public MemoryStream Crear(Stream original, Uri url)
    {
        using var source = PdfReader.Open(original, PdfDocumentOpenMode.Import);
        if (source.PageCount == 0)
            throw new InvalidDataException("El original no contiene páginas.");
        using var result = new PdfDocument();
        result.Info.Title = Leyenda;
        var cover = result.AddPage();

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

        // PDF Base 14 Helvetica uses WinAnsi here. No OS font or font download is required.
        var font = new PdfDictionary(result);
        font.Elements.SetName("/Type", "/Font");
        font.Elements.SetName("/Subtype", "/Type1");
        font.Elements.SetName("/BaseFont", "/Helvetica");
        font.Elements.SetName("/Encoding", "/WinAnsiEncoding");
        var fonts = new PdfDictionary(result);
        fonts.Elements["/F1"] = font;
        var objects = new PdfDictionary(result);
        objects.Elements["/QR"] = image.Reference!;
        var resources = new PdfDictionary(result);
        resources.Elements["/Font"] = fonts;
        resources.Elements["/XObject"] = objects;
        cover.Elements["/Resources"] = resources;
        var legend = Encoding.Latin1.GetBytes(Leyenda.Replace('—', '\u0097'));
        var commands = $"BT /F1 12 Tf 44 710 Td <{Convert.ToHexString(legend)}> Tj ET\nq 196 0 0 196 44 475 cm /QR Do Q\n";
        cover.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(commands));

        foreach (var page in source.Pages)
            result.AddPage(page);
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
}
