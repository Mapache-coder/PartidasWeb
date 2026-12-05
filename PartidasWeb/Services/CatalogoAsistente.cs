using System.Globalization;

namespace PartidasWeb.Services;

internal static class CatalogoAsistente
{
    internal const string Orientacion = "Si necesitas ayuda adicional, acude al área de Registro Civil de la Municipalidad Provincial de Huamanga.";

    internal sealed record Tema(string Pregunta, string Respuesta, string Claves, string Destino, bool Prioritario = false);

    internal static IReadOnlyList<Tema> Temas { get; } =
    [
        new("¿Qué tipos de partidas puedo consultar?",
            "Puedes consultar partidas de nacimiento, matrimonio y defunción. Si la consulta rápida está habilitada, selecciona el tipo e ingresa el DNI de ocho dígitos. La consulta pública solo indica si el catálogo ficticio contiene una coincidencia. También puedes usar la búsqueda avanzada por número de acta y año.",
            "tipos|tipo de partida|tipos de acta|nacimiento|matrimonio|defunción|fallecimiento|consulta pública|consulta rápida|consultar partida|buscar por dni|cómo consultar", "consulta"),
        new("¿Qué requisitos necesito?",
            "Para solicitar una copia, necesitas una cuenta ciudadana con correo confirmado e iniciar sesión con el código de acceso. En la búsqueda de la demostración se pide el tipo de partida, el DNI del titular y el año del hecho.",
            "requisito|requisitos|qué necesito|qué documentos necesito|qué se requiere", "solicitud"),
        new("¿Cuánto cuesta una copia?",
            $"La tarifa nacional es S/ {SolicitudesCiudadanas.Tarifa.ToString("0.00", CultureInfo.InvariantCulture)} por una copia.",
            "tarifa|tarifas|precio|costo|cuesta|cuánto cuesta|cuánto vale|valor de una copia", "solicitud"),
        new("¿Cuándo estará lista la partida?",
            $"El plazo de atención es de {SolicitudesCiudadanas.PlazoAtencion.TotalHours:0} horas consecutivas desde el pago confirmado. La reserva para pagar dura {SolicitudesCiudadanas.Reserva.TotalMinutes:0} minutos y es independiente del plazo de atención.",
            "plazo|plazos|demora|tarda|vigencia de la reserva|cuándo estará lista|cuánto tarda|tiempo de atención", "seguimiento"),
        new("¿Cuántas solicitudes activas puedo tener?",
            $"Puedes tener hasta {SolicitudesCiudadanas.MaxCupos} solicitudes activas en total, cualquiera sea el tipo de partida. En Mis trámites puedes consultar tus cupos disponibles.",
            "cupo|cupos|límite de solicitudes|solicitudes activas|cuántas solicitudes", "seguimiento"),
        new("¿Cómo solicito una partida?",
            "Si la consulta rápida ofrece «Solicitar partida», continúa desde ese botón e inicia sesión como ciudadano. Completa el año del hecho. También puedes ir directamente a la búsqueda autenticada por tipo, DNI y año del hecho. Elige una partida elegible y confirma una copia. Puedes solicitar partidas propias o de terceros del catálogo ficticio elegible.",
            "solicitar|solicito|solicitud|pedir|cómo solicito|cómo pido|sacar una partida", "solicitud"),
        new("¿Cómo realizo el pago simulado?",
            "Abre tu solicitud en Mis trámites y utiliza el pago virtual de la demostración mientras la reserva esté vigente. El sistema simula la confirmación del pago y no cobra dinero real.",
            "pago|pagos|pagar|pago virtual|pago simulado|cómo pago|cómo pagar", "seguimiento"),
        new("¿Dónde consulto el estado de mi trámite?",
            "En Mis trámites puedes abrir tu expediente y consultar su estado y su historial. Los resultados particulares se muestran únicamente en tu sesión ciudadana.",
            "seguimiento|estado|expediente|historial|mis trámites|estado de mi trámite|ver mi expediente", "seguimiento"),
        new("¿Cómo consulto una devolución?",
            "Si corresponde una devolución, el personal autorizado la evalúa y ejecuta mediante el flujo simulado. Puedes consultar su estado en el detalle de tu trámite. El desistimiento después del pago no genera una devolución.",
            "devolución|devoluciones|reembolso|reembolsos|reintegro|devolver|devolver el dinero", "seguimiento"),
        new("¿Cómo descargo mi partida?",
            "Cuando la partida esté publicada, abre el trámite en Mis trámites y usa la descarga disponible para el ciudadano que la solicitó.",
            "descarga|descargar|descargo|bajar|pdf|descargar mi partida|descargar documento", "seguimiento"),
        new("¿Cómo verifico una partida con el QR?",
            "Escanea el QR de una partida emitida o abre Verificar documento. La consulta pública informa sobre la emisión y la integridad registrada sin mostrar datos personales ni descargar el PDF. La firma de esta demostración es simulada.",
            "qr|verificar|verificación|validar|validación|código qr|verificar documento", "verificacion"),
        new("¿Cómo accedo a mi cuenta?",
            "Desde Acceso ciudadano inicia sesión y completa el código de acceso que se envía a tu correo confirmado.",
            "acceso|cuenta|iniciar sesión|entrar|código de acceso", "acceso"),
        new("¿Cómo creo una cuenta ciudadana?",
            "Abre el formulario de registro ciudadano, completa sus datos y confirma el correo antes de iniciar sesión.",
            "registro|registrar|registrarme|crear cuenta|creo una cuenta|alta ciudadana", "registro"),
        new("¿Cómo recupero mi contraseña?",
            "Abre Recuperar contraseña y sigue las instrucciones que el portal envía al correo registrado. Mantén el enlace de recuperación en privado.",
            "contraseña|clave|recuperar|recuperación|olvidé mi contraseña|recuperar contraseña|restablecer contraseña|olvidé mi clave", "recuperacion"),
        new("¿Qué hago si el acta histórica no tiene DNI?",
            "La búsqueda digital para solicitar una partida requiere DNI y año del hecho. Si el acta histórica no tiene DNI, acude al área de Registro Civil de la Municipalidad Provincial de Huamanga.",
            "sin dni|no tiene dni|no figura el dni|no consta el dni|no hay dni|no tenía dni|no tuvo dni|acta histórica|actas históricas|partida histórica|partidas históricas|acta antigua|actas antiguas|partida antigua|partidas antiguas|registro antiguo|registros antiguos|titular sin documento|no conozco el dni|no sé su dni", "", true),
    ];
}
