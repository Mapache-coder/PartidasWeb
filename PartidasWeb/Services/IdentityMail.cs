using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PartidasWeb.Data;
using PartidasWeb.Options;
using PartidasWeb.Models;

namespace PartidasWeb.Services;

public sealed class IdentityMailOptions
{
    public const string SectionName = "IdentityMail";
    public bool Enabled { get; set; }
    public string Provider { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string Sender { get; set; } = "";
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string PublicOrigin { get; set; } = "";
}

public sealed class IdentityMailOptionsValidator(IHostEnvironment environment) : IValidateOptions<IdentityMailOptions>
{
    public ValidateOptionsResult Validate(string? name, IdentityMailOptions value)
    {
        if (!value.Enabled)
            return ValidateOptionsResult.Success;

        var originValid = Uri.TryCreate(value.PublicOrigin, UriKind.Absolute, out var origin)
            && string.IsNullOrEmpty(origin.UserInfo) && origin.PathAndQuery == "/" && origin.Fragment.Length == 0;
        var providerValid = value.Provider switch
        {
            "Mailpit" => environment.IsDevelopment()
                && value.Host is "localhost" or "127.0.0.1" or "::1"
                && originValid && origin!.IsLoopback && origin.Scheme is "http" or "https",
            "AuthorizedSmtp" => originValid && origin!.Scheme == "https"
                && !string.IsNullOrWhiteSpace(value.UserName) && IntegrationSecret.IsConfigured(value.Password),
            _ => false
        };
        return providerValid && !string.IsNullOrWhiteSpace(value.Host) && value.Port is > 0 and <= 65535
            && MailAddress.TryCreate(value.Sender, out var address) && address.Address == value.Sender
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("La configuración habilitada de correo de identidad no es válida.");
    }
}

public enum IdentityMailResult { Accepted, Failed, Uncertain }

public interface IIdentityMail
{
    Task<IdentityMailResult> SendAsync(string recipient, IdentityChallengePurpose purpose, string content, Guid correlation,
        CancellationToken cancellationToken);
}

public interface ICorreoOperativo
{
    Task<IdentityMailResult> EnviarAsync(string destinatario, TipoAvisoTramite tipo, Guid correlacion, CancellationToken ct);
}

public sealed class SmtpIdentityMail(IOptions<IdentityMailOptions> options, ILogger<SmtpIdentityMail> logger) : IIdentityMail, ICorreoOperativo
{
    public Task<IdentityMailResult> SendAsync(string recipient, IdentityChallengePurpose purpose, string content, Guid correlation,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled) return Task.FromResult(IdentityMailResult.Failed);
        var subject = purpose switch
        {
            IdentityChallengePurpose.Login => "Código de acceso",
            IdentityChallengePurpose.ConfirmEmail => "Confirmación de correo",
            IdentityChallengePurpose.ResetPassword => "Recuperación de contraseña",
            IdentityChallengePurpose.ChangeEmail => "Confirmación de cambio de correo",
            IdentityChallengePurpose.EmailChanged => "Correo de cuenta actualizado",
            _ => throw new ArgumentOutOfRangeException(nameof(purpose))
        };
        var accion = purpose switch
        {
            IdentityChallengePurpose.ConfirmEmail => "Confirmar correo",
            IdentityChallengePurpose.ResetPassword => "Restablecer contraseña",
            IdentityChallengePurpose.ChangeEmail => "Confirmar cambio de correo",
            _ => null
        };
        return EntregarAsync(recipient, subject, purpose.ToString(), content, correlation, cancellationToken, accion, content,
            purpose == IdentityChallengePurpose.Login);
    }

    public Task<IdentityMailResult> EnviarAsync(string destinatario, TipoAvisoTramite tipo, Guid correlacion, CancellationToken ct) =>
        EntregarAsync(destinatario, "Aviso de trámite", tipo.ToString(), AvisosOperativos.Texto(tipo) + " Consulta el portal.",
            correlacion, ct, "Ir a MiPartida Digital", options.Value.PublicOrigin);

    public Task<IdentityMailResult> EnviarAccesoMunicipalAsync(string destinatario, string enlace, Guid correlacion, CancellationToken ct) =>
        EntregarAsync(destinatario, "Acceso municipal", "AccesoMunicipal", "Activa o recupera tu acceso municipal con este enlace de un solo uso: " + enlace,
            correlacion, ct, "Activar o recuperar acceso", enlace);

    private async Task<IdentityMailResult> EntregarAsync(string recipient, string subject, string purpose, string content, Guid correlation,
        CancellationToken cancellationToken, string? accion, string? destino, bool esOtp = false)
    {
        var settings = options.Value;
        if (!settings.Enabled) return IdentityMailResult.Failed;
        try
        {
            var texto = esOtp ? $"{content}\n\n{PlantillaCorreoInstitucional.AvisoOtp}"
                : accion == "Ir a MiPartida Digital" ? $"{content}\n\n{settings.PublicOrigin}" : content;
            using var message = new MailMessage(settings.Sender, recipient, $"MiPartida Digital · {subject}", texto)
            {
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8
            };
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                PlantillaCorreoInstitucional.Html(subject, content, settings.PublicOrigin, accion, destino, esOtp),
                Encoding.UTF8, MediaTypeNames.Text.Html));
            using var smtp = new SmtpClient(settings.Host, settings.Port);
            if (settings.Provider == "AuthorizedSmtp")
            {
                smtp.EnableSsl = true;
                smtp.Credentials = new NetworkCredential(settings.UserName, settings.Password);
            }
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            await smtp.SendMailAsync(message, timeout.Token);
            logger.LogInformation("M06 aceptado por el transporte. Propósito {Purpose}. Correlación {Correlation}", purpose, correlation);
            return IdentityMailResult.Accepted;
        }
        catch (Exception error) when (error is SmtpFailedRecipientException or FormatException ||
            error is SmtpException smtpError && (int)smtpError.StatusCode is >= 400 and <= 599)
        {
            logger.LogWarning("M06 rechazado por el transporte. Propósito {Purpose}. Correlación {Correlation}", purpose, correlation);
            return IdentityMailResult.Failed;
        }
        catch (Exception error) when (error is SmtpException or OperationCanceledException or FormatException or InvalidOperationException)
        {
            logger.LogWarning("M06 entrega incierta. Propósito {Purpose}. Correlación {Correlation}", purpose, correlation);
            return IdentityMailResult.Uncertain;
        }
    }
}

public sealed class ConfirmationTokenOptions : DataProtectionTokenProviderOptions
{
    public const string ProviderName = "V2ConfirmEmail";
}

public sealed class RecoveryTokenOptions : DataProtectionTokenProviderOptions
{
    public const string ProviderName = "V2ResetPassword";
}

public sealed class ConfirmationTokenProvider(Microsoft.AspNetCore.DataProtection.IDataProtectionProvider protection,
    IOptions<ConfirmationTokenOptions> options, ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
    : DataProtectorTokenProvider<ApplicationUser>(protection, options, logger);

public sealed class RecoveryTokenProvider(Microsoft.AspNetCore.DataProtection.IDataProtectionProvider protection,
    IOptions<RecoveryTokenOptions> options, ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
    : DataProtectorTokenProvider<ApplicationUser>(protection, options, logger);
