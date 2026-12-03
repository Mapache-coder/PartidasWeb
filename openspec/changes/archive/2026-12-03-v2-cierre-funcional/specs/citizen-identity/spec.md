## ADDED Requirements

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
