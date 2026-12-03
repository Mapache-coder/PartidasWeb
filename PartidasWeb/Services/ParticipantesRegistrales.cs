using PartidasWeb.Models;

namespace PartidasWeb.Services;

internal static class ParticipantesRegistrales
{
    internal static void Registrar(ActaRegistral acta)
    {
        var rol = acta.TipoActa switch
        {
            TipoActa.Matrimonio => RolParticipanteRegistral.Contrayente,
            TipoActa.Defuncion => RolParticipanteRegistral.Fallecido,
            _ => RolParticipanteRegistral.Titular
        };
        RegistrarPosicion(acta, 1, rol, acta.TitularPrincipal, acta.DniTitularPrincipal);
        if (acta.TipoActa == TipoActa.Matrimonio && !string.IsNullOrWhiteSpace(acta.TitularSecundario))
            RegistrarPosicion(acta, 2, rol, acta.TitularSecundario, acta.DniTitularSecundario);
    }

    private static void RegistrarPosicion(ActaRegistral acta, byte posicion, RolParticipanteRegistral rol, string nombre, string? dni)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return;
        var anterior = acta.Participantes.Where(x => x.Posicion == posicion).MaxBy(x => x.Revision);
        if (anterior?.NombreHistorico == nombre && anterior.Dni == dni && anterior.Rol == rol)
            return;
        var persona = anterior is null || (dni != null && anterior.Dni != null && anterior.Dni != dni) ? new PersonaRegistral() : null;
        var participante = new ParticipanteRegistral
        {
            ActaRegistralId = acta.ActaRegistralId, Posicion = posicion, Rol = rol, Revision = (anterior?.Revision ?? 0) + 1,
            NombreHistorico = nombre, Dni = dni, PersonaRegistralId = persona?.Id ?? anterior!.PersonaRegistralId
        };
        if (persona is not null)
            participante.Persona = persona;
        acta.Participantes.Add(participante);
    }
}
