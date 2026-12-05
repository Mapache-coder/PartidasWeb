# citizen-identity Specification

## Purpose

Establece el ciclo verificable de una cuenta ciudadana, desde el cotejo de identidad ficticia hasta la autenticación por correo y la revocación de sesiones.

## Requirements

### Requirement: Registrar una cuenta ciudadana verificada

El sistema SHALL comprobar DNI y fecha de emisión con RENIEC simulado y datos ficticios, validar correo y contraseña de al menos 12 caracteres y crear atómicamente una cuenta pendiente de confirmación con el único rol Ciudadano (RF-01/12, RN-12/15, CU-09, PER-04).

#### Scenario: Alta válida

- **WHEN** el cotejo coincide y los datos son válidos
- **THEN** se crea una cuenta pendiente y se solicita la entrega del enlace de confirmación

#### Scenario: Cotejo negativo o indisponible

- **WHEN** el DNI no existe en la fixture, la fecha difiere o el simulador falla
- **THEN** no se crea ni se verifica una cuenta y se devuelve un resultado seguro

#### Scenario: Alta duplicada

- **WHEN** el DNI o correo normalizado ya existe o dos altas compiten por esos valores
- **THEN** persiste como máximo una cuenta con rol asignado y la respuesta pública no identifica la cuenta existente

#### Scenario: Rol institucional solicitado desde el alta

- **WHEN** la petición incluye roles o permisos institucionales
- **THEN** no se otorga ninguna facultad institucional

#### Scenario: Contraseña por debajo de la política

- **WHEN** la contraseña tiene menos de 12 caracteres o incumple protecciones vigentes
- **THEN** no se guarda la cuenta

### Requirement: Confirmar el correo registrado

El sistema SHALL aceptar un enlace de confirmación solo durante 24 horas, una vez y para el identificador interno, correo y propósito vinculados. El reenvío SHALL exigir al menos 60 segundos desde el último envío de confirmación de la cuenta y ofrecer una respuesta pública que evite enumeración. El límite de reenvío SHALL persistir ante reinicios (RF-18/34, SEG-13, PER-05, PD-05).

#### Scenario: Confirmación válida

- **WHEN** se presenta el enlace vigente para el titular y correo correctos
- **THEN** se confirma el correo y se consume el enlace sin emitir sesión completa

#### Scenario: Confirmación inválida expirada o reutilizada

- **WHEN** el enlace se altera, expira, fue consumido, coincide con otro propósito o el correo cambió
- **THEN** no se concede sesión ni se modifica la confirmación

#### Scenario: Reenvío de confirmación

- **WHEN** se solicita otro enlace para una cuenta elegible, inexistente o ya confirmada
- **THEN** la respuesta pública no distingue los casos y el envío elegible respeta el intervalo de 60 segundos e invalida el enlace sustituido

### Requirement: Completar el acceso ciudadano por correo

El sistema SHALL validar DNI y contraseña con Identity, conservar bloqueo y retorno local, y emitir la sesión ciudadana solo después de confirmar correo y consumir un OTP válido para la cuenta y el flujo en curso (RF-11/12/19, RN-17, SEG-14, PER-06).

#### Scenario: Contraseña incorrecta o bloqueo

- **WHEN** las credenciales no son válidas o la cuenta está bloqueada
- **THEN** se mantiene la respuesta genérica y no se emite sesión ni se habilita el OTP

#### Scenario: Correo sin confirmar

- **WHEN** la contraseña es válida pero el correo está pendiente
- **THEN** no se emite sesión ciudadana ni se envía OTP de acceso

#### Scenario: Ruta protegida con segundo paso pendiente

- **WHEN** la cuenta tiene contraseña válida y aún debe completar el OTP
- **THEN** el acceso ciudadano se deniega y las guardas por recurso se conservan

#### Scenario: OTP válido

- **WHEN** la cuenta elegible presenta el código vigente correcto para su desafío
- **THEN** se consume una sola vez y se emite una sesión para el ID interno con retorno local verificado

#### Scenario: Perfil institucional como vía alternativa

- **WHEN** una cuenta intenta usar otro perfil para acceder a una operación ciudadana sin segundo paso
- **THEN** la operación ciudadana sigue denegada y las facultades institucionales conservan sus políticas

#### Scenario: Navegación pública con sesión completa

- **WHEN** el ciudadano con sesión vigente navega a «Buscar acta» y vuelve a una acción protegida con los permisos requeridos
- **THEN** conserva el acceso mediante la sesión vigente y esa navegación no inicia un OTP nuevo
- **AND** la confirmación inicial de correo sigue siendo un enlace de propósito distinto y un nuevo inicio ciudadano exige el OTP válido según las reglas vigentes
- **AND** las consultas públicas y el polling no prolongan el límite de 60 minutos de inactividad ciudadana y una sesión expirada o revocada requiere nueva autenticación

### Requirement: Expirar la sesión ciudadana por inactividad

El servidor SHALL expirar la sesión ciudadana tras 60 minutos sin actividad válida y SHALL exigir un nuevo acceso con DNI, contraseña y OTP. El estado SHALL conservarse ante solicitudes concurrentes y reinicios y SHALL respetar la revocación por SecurityStamp.

#### Scenario: Límite de inactividad

- **WHEN** se presenta una sesión ciudadana válida con 59 minutos y 59 segundos de inactividad o con al menos 60 minutos
- **THEN** se admite el primer caso y se rechaza el segundo

#### Scenario: Actividad interactiva autorizada

- **WHEN** se completa una navegación ciudadana interactiva y autorizada antes del límite
- **THEN** el servidor registra la última actividad válida

#### Scenario: Petición que no renueva la sesión

- **WHEN** se consulta un recurso público o estático, se ejecuta una comprobación automática o se rechaza una petición
- **THEN** la última actividad queda intacta

#### Scenario: Renovación concurrente y reinicio

- **WHEN** compiten una renovación y una expiración o se reinicia la aplicación
- **THEN** el estado confirmado en SQL impide revivir una sesión expirada y conserva las revocaciones vigentes

### Requirement: Controlar el ciclo del OTP

El OTP SHALL ser criptográfico, de seis dígitos, válido cinco minutos y con cinco intentos. El reenvío SHALL esperar 60 segundos como mínimo, sustituir el código y conservar los intentos. El quinto fallo SHALL bloquear el flujo durante 15 minutos. El contador, el reenvío y el bloqueo SHALL persistir ante reinicios. La reapertura SHALL exigir DNI y contraseña verificados (RF-19, PD-05).

#### Scenario: Código incorrecto expirado o reutilizado

- **WHEN** el código no coincide, expiró, fue reemplazado o ya se consumió
- **THEN** no se emite sesión y los fallos computables se registran de forma atómica

#### Scenario: Reenvío prematuro

- **WHEN** se intenta reenviar antes de 60 segundos
- **THEN** no se sustituye ni se amplía la vigencia del código

#### Scenario: Intentos agotados

- **WHEN** se agota el presupuesto o se reenvía durante el flujo
- **THEN** el flujo no recupera intentos por reenvío ni por intentos de acceso paralelos y el quinto fallo inicia el bloqueo durable de 15 minutos

#### Scenario: Reapertura tras el bloqueo del OTP

- **WHEN** se intenta reenviar o iniciar otro desafío durante el bloqueo, o se presenta el contexto anterior después de vencer el plazo
- **THEN** se rechaza la operación y solo una nueva verificación de DNI y contraseña después del plazo permite iniciar otro desafío, incluso si la aplicación fue reiniciada

#### Scenario: Verificación concurrente

- **WHEN** dos peticiones presentan el mismo OTP vigente o coinciden verificación y sustitución
- **THEN** solo se consolida un resultado compatible con el estado vigente y como máximo una consumición emite sesión

### Requirement: Recuperar la contraseña y revocar sesiones previas

El sistema SHALL responder de forma genérica a la solicitud por correo y aceptar el token de recuperación solo durante 30 minutos y una vez. El reenvío SHALL exigir al menos 60 segundos desde el último envío de recuperación de la cuenta y conservar ese límite ante reinicios. El cambio de contraseña SHALL aplicar la política aprobada y revocar las sesiones previas (RF-01/11, RN-18, SEG-12, PER-07/08, PD-05).

#### Scenario: Correo conocido o desconocido

- **WHEN** se solicita recuperación con un correo válido
- **THEN** la respuesta pública es equivalente y solo una cuenta elegible con correo confirmado recibe el enlace

#### Scenario: Reenvío de recuperación

- **WHEN** se solicita el reenvío para una cuenta elegible
- **THEN** solo se emite un nuevo enlace si han pasado al menos 60 segundos desde el último envío, incluso si la aplicación fue reiniciada, y se invalida el enlace sustituido

#### Scenario: Restablecimiento válido

- **WHEN** se presenta un token vigente y una nueva contraseña válida
- **THEN** se cambia la contraseña, se consume el token y las sesiones previas dejan de autorizar desde su siguiente solicitud protegida

#### Scenario: Token reutilizado expirado o concurrente

- **WHEN** se repite el enlace, vence su vigencia o dos peticiones intentan consumirlo
- **THEN** como máximo se confirma un cambio y los rechazos no modifican credenciales ni sesiones

### Requirement: Auditar decisiones de identidad sin secretos

El sistema SHALL registrar los resultados efectivos de alta, confirmación, acceso, OTP, recuperación y denegaciones usando la correlación existente y actor interno o contexto anónimo (RF-13, RN-40, RNF-10, DEC-13).

#### Scenario: Resultados de identidad registrados

- **WHEN** un paso se realiza, queda pendiente o se rechaza
- **THEN** la auditoría distingue el resultado y omite contraseñas, OTP, tokens, enlaces completos y DNI innecesarios

#### Scenario: Fallo de auditoría

- **WHEN** falla el registro de una decisión o entrega
- **THEN** se aplica el tratamiento del cambio de seguridad, con diagnóstico minimizado y sin conceder acceso por ese fallo

#### Scenario: Bloqueo, inactividad y revocación

- **WHEN** se bloquea el OTP o se rechaza una sesión ciudadana por inactividad o revocación
- **THEN** la auditoría distingue el motivo sin registrar secretos y un fallo de almacenamiento conserva la denegación

### Requirement: Consultar el perfil propio y cambiar la contraseña con autenticación

M01 SHALL ofrecer al ciudadano con sesión completa una consulta privada de su perfil y el cambio autenticado de contraseña. SHALL mantener de solo lectura el DNI y los nombres vinculados a la verificación registral y reutilizar controles de Identity, autorización y revocación (RF-12/18/19).

#### Scenario: Perfil propio y datos registrales protegidos

- **WHEN** el ciudadano autenticado consulta su perfil o intenta modificar DNI o nombres registrales mediante una ruta directa o un formulario
- **THEN** únicamente obtiene sus datos autorizados y el servidor deniega la edición libre de esos atributos sin cambiar su identidad o relaciones

#### Scenario: Cambio autenticado de contraseña

- **WHEN** el propietario con sesión vigente acredita la contraseña actual y presenta una contraseña nueva válida mediante una petición protegida
- **THEN** se registra el cambio, se revocan las sesiones y credenciales temporales previas y se audita el resultado sin contraseñas ni tokens
- **AND** la solicitud ajena, la contraseña incorrecta y la revisión obsoleta no modifican la cuenta ni sus expedientes

### Requirement: Cambiar el correo ciudadano mediante confirmación del nuevo destinatario

M01 SHALL exigir sesión ciudadana completa, contraseña vigente y antifalsificación para iniciar el cambio de correo. SHALL verificar disponibilidad y unicidad del nuevo correo normalizado, mantener vigente el anterior hasta la confirmación y usar un enlace de un solo uso que venza a los 30 minutos. SHALL reutilizar límites persistentes de intentos y reenvíos (RF-12/13/18/34).

#### Scenario: Solicitud y confirmación de cambio válida

- **WHEN** el propietario inicia el cambio y confirma el nuevo correo con el enlace vigente a través de una petición protegida
- **THEN** el servidor revalida la autorización vigente del propietario, consume el enlace y actualiza el correo una sola vez, conservando identidad, expedientes, pagos, documentos y vínculos
- **AND** revoca sesiones, enlaces y desafíos temporales previos, y registra un aviso recuperable al correo anterior después de confirmar el cambio
- **AND** la auditoría omite contraseñas, enlaces y tokens

#### Scenario: Correo ocupado, concurrencia y enlace inválido

- **WHEN** el correo pertenece a otra cuenta, dos cambios compiten por el mismo correo o se presenta un enlace vencido, consumido o incompatible con la revisión vigente
- **THEN** la unicidad persistente y el consumo atómico impiden resultados incompatibles. El intento rechazado conserva el correo vigente y las relaciones y no genera un aviso de cambio confirmado

#### Scenario: Abuso, reenvío y fallos de transporte

- **WHEN** se solicita un reenvío o se exceden los límites de intentos
- **THEN** el servidor aplica los controles persistentes incluso ante reinicios. El reenvío no permite reutilizar enlaces sustituidos ni eludir los límites
- **AND** los envíos iniciales y reenvíos se cuentan juntos por cuenta, con intervalo de 60 segundos y topes de 3 en 15 minutos y 10 por hora
- **AND** cinco comprobaciones fallidas de contraseña bloquean el cambio durante 15 minutos por cuenta. Cambiar destinatario, pestaña o proceso no reinicia los límites
- **AND** un fallo del aviso al correo anterior se registra para reintento sin deshacer un cambio ya confirmado

### Requirement: Destacar la política de contraseña en el formulario

El portal SHALL mostrar los requisitos de Identity antes de introducir una contraseña nueva en registro, recuperación, perfil y activación municipal, con contraste en ambos temas y movimiento decorativo breve que se desactive para quien prefiera movimiento reducido.

#### Scenario: Orientación visible en ambos temas

- **WHEN** el ciudadano o personal municipal abre un formulario de contraseña nueva
- **THEN** los requisitos MUST aparecer en un recuadro destacado y asociado al control
- **AND** la interfaz MUST conservar la política vigente y permitir leer los requisitos sin animación

### Requirement: Orientar la gestión de contraseñas y del OTP

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-003, HAL-004, HAL-010, HAL-011).

#### Scenario: Política vigente visible antes de ingresar credenciales

- **WHEN** el usuario establece, cambia o recupera una contraseña o completa el desafío OTP
- **THEN** la interfaz MUST mostrar la política aplicable, comunicar el establecimiento efectivo cuando corresponda y explicar vigencia, reenvío y límites del OTP sin debilitar la privacidad
