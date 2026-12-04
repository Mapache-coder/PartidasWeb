using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace PartidasWeb.Services;

public sealed record DatosConstanciaFinanciera(Guid ExpedienteId, string Expediente, Guid Referencia, decimal Importe,
    string Moneda, DateTimeOffset FechaUtc, bool Devolucion);

public sealed class ConstanciasFinancieras(AuditoriaDbContext db)
{
    public const string Leyenda = "OPERACIÓN SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR TRIBUTARIO";

    public Task<DatosConstanciaFinanciera?> PagoAsync(string propietario, Guid expediente, CancellationToken ct) =>
        (from solicitud in db.SolicitudesCiudadanas.AsNoTracking()
         join pago in db.HechosSolicitudes.AsNoTracking() on solicitud.ExpedienteId equals pago.ExpedienteId
         join cobro in db.CobrosSatV2.AsNoTracking() on pago.Referencia equals cobro.Referencia
         where solicitud.ExpedienteId == expediente && solicitud.SolicitanteId == propietario &&
             pago.Tipo == TipoHechoSolicitud.PagoConfirmado && pago.Resultado == "APLICADO" &&
             pago.OrdenId == solicitud.OrdenId && pago.OcurridoUtc == solicitud.PagoConfirmadoUtc &&
             cobro.OrdenId == pago.OrdenId && cobro.ExpedienteId == expediente && cobro.FechaUtc == pago.OcurridoUtc &&
             pago.Importe != null && pago.Moneda != null
         select new DatosConstanciaFinanciera(expediente, solicitud.Expediente.NumeroExpediente, pago.Referencia,
             pago.Importe!.Value, pago.Moneda!, pago.OcurridoUtc, false)).SingleOrDefaultAsync(ct);

    public Task<DatosConstanciaFinanciera?> DevolucionAsync(string propietario, Guid id, CancellationToken ct) =>
        DevolucionesAcreditadas(db).Where(x => x.Id == id && x.Solicitud.SolicitanteId == propietario)
            .Select(x => new DatosConstanciaFinanciera(x.ExpedienteId, x.Solicitud.Expediente.NumeroExpediente,
                x.Id, x.Importe, x.Moneda, x.CompletadaUtc!.Value, true)).SingleOrDefaultAsync(ct);

    private static IQueryable<DevolucionSatV2> DevolucionesAcreditadas(AuditoriaDbContext db) =>
        db.DevolucionesSatV2.AsNoTracking().Where(x =>
            x.Estado == EstadoDevolucionSat.Completada && x.CompletadaUtc != null &&
            db.HechosSolicitudes.Any(h => h.Tipo == TipoHechoSolicitud.DevolucionCompletada && h.Referencia == x.Id &&
                h.ExpedienteId == x.ExpedienteId && h.Resultado == "APLICADO"));

    public Task<List<Guid>> ConstanciasPropiasAsync(string propietario, Guid expediente, CancellationToken ct) =>
        DevolucionesAcreditadas(db).Where(x => x.ExpedienteId == expediente && x.Solicitud.SolicitanteId == propietario)
            .Select(x => x.Id).ToListAsync(ct);

    public static byte[] Crear(DatosConstanciaFinanciera datos)
    {
        using var pdf = new PdfDocument();
        var titulo = datos.Devolucion ? "Constancia de devolución" : "Constancia de pago";
        pdf.Info.Title = titulo;
        var pagina = pdf.AddPage();
        pagina.Size = PdfSharp.PageSize.A4;
        using (var lienzo = XGraphics.FromPdfPage(pagina))
        {
            var verde = new XSolidBrush(XColor.FromArgb(9, 79, 74));
            var ancho = pagina.Width.Point - 88;
            XRect Fila(int y, int alto = 25) => new(44, y, ancho, alto);
            var cuerpo = FuenteConstancia.Fuente(13);
            var etiqueta = FuenteConstancia.Fuente(11);
            lienzo.DrawRectangle(XBrushes.White, 0, 0, pagina.Width.Point, pagina.Height.Point);
            lienzo.DrawRectangle(verde, Fila(42, 4));
            lienzo.DrawString("Municipalidad Provincial de Huamanga", etiqueta, verde, Fila(55), XStringFormats.CenterLeft);
            lienzo.DrawString(titulo, FuenteConstancia.Fuente(23), verde, Fila(96, 38), XStringFormats.CenterLeft);
            var concepto = datos.Devolucion ? "Devolución íntegra del cobro acreditado" : "Una copia de partida registral";
            var importe = datos.Importe.ToString("0.00", CultureInfo.InvariantCulture);
            var hora = HorarioPeruano.Local(datos.FechaUtc).ToString("dd/MM/yyyy HH:mm:ss 'UTC'zzz", CultureInfo.InvariantCulture);
            var detalles = new (string Nombre, string Valor)[]
            {
                ("Expediente", datos.Expediente),
                ("Referencia financiera", datos.Referencia.ToString("D")),
                ("Concepto", concepto),
                ("Importe", $"S/ {importe} {datos.Moneda}"),
                ("Fecha y hora peruana", hora),
                ("Estado", datos.Devolucion ? "Devolución completada" : "Pago confirmado")
            };
            for (var i = 0; i < detalles.Length; i++)
            {
                lienzo.DrawString(detalles[i].Nombre, etiqueta, verde, Fila(156 + i * 60), XStringFormats.CenterLeft);
                lienzo.DrawString(detalles[i].Valor, cuerpo, XBrushes.Black, Fila(178 + i * 60), XStringFormats.CenterLeft);
            }
            lienzo.DrawRectangle(verde, Fila(540, 2));
            lienzo.DrawString(Leyenda, etiqueta, verde, Fila(550, 36), XStringFormats.CenterLeft);
        }
        using var salida = new MemoryStream();
        pdf.Save(salida, closeStream: false);
        return salida.ToArray();
    }
}
