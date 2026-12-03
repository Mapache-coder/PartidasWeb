## ADDED Requirements

### Requirement: Expirar la sesión municipal por inactividad en el servidor

El servidor SHALL expirar la sesión municipal tras 30 minutos sin actividad válida mediante el mecanismo persistente compartido. SHALL revalidar SecurityStamp, habilitación y capacidades vigentes y preservar el límite ciudadano de 60 minutos definido en `citizen-identity` (RF-12/19/29, RN-43).

#### Scenario: Límite institucional y separación de perfiles

- **WHEN** el personal municipal accede con 29 minutos y 59 segundos de inactividad o con al menos 30 minutos
- **THEN** el servidor admite el primer caso si el acceso sigue autorizado y exige nuevo acceso municipal tras el segundo
- **AND** el perfil ciudadano conserva sus 60 minutos y autenticación correspondiente

#### Scenario: Consultas automáticas, revocación y concurrencia

- **WHEN** se consulta un estado automáticamente, se pierde habilitación o permiso, o una petición compite con una expiración o un reinicio
- **THEN** las consultas automáticas, las notificaciones y los temporizadores no registran actividad ni amplían la cookie. El estado persistido impide renovar sesiones expiradas o revocadas y se deniegan las operaciones sin capacidad vigente

#### Scenario: Advertencia de inactividad y continuación voluntaria

- **WHEN** a una sesión ciudadana o municipal válida le quedan dos minutos de inactividad
- **THEN** el portal presenta una advertencia pasiva con opciones para continuar o cerrar la sesión
- **AND** solo una acción voluntaria autorizada y protegida contra falsificación puede continuar esa sesión. Desde el vencimiento se exige nueva autenticación

### Requirement: Delegar la resolución de imposibilidad de emisión

M08 SHALL proteger la resolución de imposibilidad de emisión con la capacidad explícita `ResolverImposibilidadEmision` y el alcance de delegación administrativo existente. SHALL mantener separadas la resolución, la autorización financiera y la ejecución.

#### Scenario: Capacidad explícita vigente

- **WHEN** se delega la capacidad o se resuelve una propuesta mediante un acceso directo
- **THEN** se validan el rol, las capacidades vigentes y el alcance de delegación. Una cuenta no obtiene la capacidad por autoasignación ni por tener únicamente facultad financiera o de supervisión
