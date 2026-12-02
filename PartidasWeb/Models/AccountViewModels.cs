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

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required, StringLength(200), Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, StringLength(20), Display(Name = "DNI")]
    public string Dni { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254), Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ForgotPasswordViewModel
{
    [Required, EmailAddress, StringLength(254), Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}
