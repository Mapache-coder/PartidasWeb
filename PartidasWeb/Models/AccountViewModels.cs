using System.ComponentModel.DataAnnotations;

namespace PartidasWeb.Models;

public enum LoginProfile
{
    Ciudadano,
    PersonalMunicipal
}

public sealed class LoginViewModel
{
    [Required, StringLength(256), Display(Name = "DNI o usuario")]
    public string UserName { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required, Display(Name = "Perfil de acceso")]
    public LoginProfile Profile { get; set; } = LoginProfile.Ciudadano;

    [DataType(DataType.Date), Display(Name = "Fecha de emisión del DNI")]
    public DateOnly? FechaEmision { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required, StringLength(200), Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, RegularExpression("[0-9]{8}"), Display(Name = "DNI")]
    public string Dni { get; set; } = string.Empty;

    [Required, DataType(DataType.Date), Display(Name = "Fecha de emisión del DNI")]
    public DateOnly? FechaEmision { get; set; }

    [Required, EmailAddress, StringLength(254), Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa la contraseña."), StringLength(100, MinimumLength = 12, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres."), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña."), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden."), Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ForgotPasswordViewModel
{
    [Required, EmailAddress, StringLength(254), Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}

public sealed class CitizenOtpViewModel
{
    [Required, StringLength(2048)]
    public string? Context { get; set; }

    [Required, RegularExpression("[0-9]{6}"), Display(Name = "Código de verificación")]
    public string Code { get; set; } = string.Empty;
}

public class AccountLinkViewModel
{
    [Required, StringLength(4096)]
    public string Token { get; set; } = string.Empty;
}

public sealed class ResetPasswordViewModel : AccountLinkViewModel
{
    [Required(ErrorMessage = "Ingresa la nueva contraseña."), StringLength(100, MinimumLength = 12, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres."), DataType(DataType.Password), Display(Name = "Nueva contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña."), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden."), Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
