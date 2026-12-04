using System.Net;

namespace PartidasWeb.Services;

internal static class PlantillaCorreoInstitucional
{
    public static string AvisoOtp => $"El código vence en {CitizenIdentity.OtpLifetime.TotalMinutes:0} minutos. No compartas este código.";

    public static string Html(string asunto, string contenido, string origen, string? accion, string? destino, bool esOtp)
    {
        var cuerpo = WebUtility.HtmlEncode(contenido);
        var enlace = "";
        if (accion is not null && Uri.TryCreate(origen, UriKind.Absolute, out var portal) &&
            Uri.TryCreate(destino, UriKind.Absolute, out var url) &&
            url.Scheme is "http" or "https" && url.UserInfo.Length == 0 &&
            Uri.Compare(portal, url, UriComponents.SchemeAndServer, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) == 0)
        {
            if (string.Equals(destino, contenido, StringComparison.Ordinal))
                cuerpo = "Usa el enlace de un solo uso para completar la operación.";
            else if (contenido.EndsWith(" " + destino, StringComparison.Ordinal))
                cuerpo = WebUtility.HtmlEncode(contenido[..^(destino!.Length + 1)]);
            enlace = $"""<p><a href="{WebUtility.HtmlEncode(url.AbsoluteUri)}" style="color:#115e59;font-weight:bold;text-decoration:underline">{WebUtility.HtmlEncode(accion)}</a></p>""";
        }

        var bloque = esOtp
            ? $"""<p align="center" style="font: bold 32px Arial,sans-serif;color:#115e59">{cuerpo}</p><p>{WebUtility.HtmlEncode(AvisoOtp)}</p>"""
            : $"<p>{cuerpo}</p>";
        return $"""
            <!doctype html>
            <html lang="es"><body style="margin:0;background-color:#f8fafc;color:#1e293b;font:16px Arial,sans-serif">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:600px;margin:0 auto;background-color:#fff">
                <tr><td bgcolor="#115e59" style="padding:16px 24px;color:#fff;border-bottom:2px solid #bfa14a">MiPartida Digital</td></tr>
                <tr><td style="padding:24px">
                  <h1 style="font-size:22px">{WebUtility.HtmlEncode(asunto)}</h1>
                  {bloque}
                  {enlace}
                  <p style="color:#475569">Registro Civil · Municipalidad Provincial de Huamanga</p>
                </td></tr>
              </table>
            </body></html>
            """;
    }
}
