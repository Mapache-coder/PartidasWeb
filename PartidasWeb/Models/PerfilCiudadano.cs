using System.ComponentModel.DataAnnotations;

namespace PartidasWeb.Models;

public sealed record PerfilCiudadano(string? Dni, string? Nombre, string? Correo);

public sealed class CambioContrasenaCiudadana
{
    [Required, StringLength(256)]
    public string Actual { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 12)]
    public string Nueva { get; set; } = "";
}

public sealed class CambioCorreoCiudadano
{
    [Required, EmailAddress, StringLength(256)]
    public string Correo { get; set; } = "";
    [Required, StringLength(256)]
    public string Actual { get; set; } = "";
}
