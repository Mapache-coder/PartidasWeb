## MODIFIED Requirements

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
