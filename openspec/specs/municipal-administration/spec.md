# municipal-administration Specification

## Purpose
Supervisar la operación del portal y administrar personal municipal con permisos explícitos, datos persistidos y consultas controladas.

## Requirements

### Requirement: Administrar cuentas municipales sin escalamiento indebido

El sistema SHALL permitir a administradores con concesión explícita gestionar habilitación, roles y capacidades municipales según una lista de delegación autorizada. SHALL conservar la separación operativa y proteger transaccionalmente al último administrador habilitado con facultad de gestión (RF-12/29, PER-40, RN-43).

#### Scenario: Cambio municipal autorizado

- **WHEN** un administrador autorizado cambia una cuenta municipal con revisión vigente, motivo y antifalsificación
- **THEN** se aplica únicamente la operación permitida y se registra su resultado sin revelar credenciales

#### Scenario: Habilitación y revocación efectiva

- **WHEN** se deshabilita una cuenta municipal o se revoca una capacidad
- **THEN** sus accesos institucionales y operaciones protegidas reflejan el estado vigente incluso en sesiones iniciadas previamente
- **AND** los flujos de las cuentas ciudadanas permanecen sujetos a sus políticas propias

#### Scenario: Activación y recuperación municipal de uso único

- **WHEN** un administrador autorizado prepara el alta o la recuperación de una cuenta municipal habilitada
- **THEN** se usa un enlace temporal de un solo uso y el personal establece su contraseña sin exponerla al administrador ni habilitar registro público
- **AND** una cuenta deshabilitada o pendiente de activación queda excluida de nuevas asignaciones y conserva las vigentes para reasignación autorizada

#### Scenario: Aprovisionamiento administrativo inicial

- **WHEN** un operador autorizado prepara desde el host un entorno sin administración municipal habilitada
- **THEN** aprovisiona un único acceso inicial con credenciales externas seguras y auditoría, manteniendo la protección contra altas iniciales concurrentes

#### Scenario: Escalamiento o eliminación del último privilegio administrativo

- **WHEN** se intenta autoelevar privilegios, conceder una facultad no delegable o eliminar la última cuenta administrativa habilitada mediante cambios individuales o concurrentes
- **THEN** se deniegan las operaciones incompatibles sin dejar privilegios indebidos ni perder la última cuenta administradora habilitada

### Requirement: Presentar indicadores y supervisión con acceso acotado

El panel SHALL usar agregados de datos persistidos con fuente, periodo y definición. SHALL consultar responsables, plazos originales y carga autorizada y utilizar la reasignación vigente con permiso explícito (RF-08/09/21/23, PER-37/38/39, CT-11/24).

#### Scenario: Indicadores sustentados por registros existentes

- **WHEN** un administrador autorizado consulta el panel con filtros válidos
- **THEN** los indicadores reflejan los registros persistidos del periodo y distinguen intentos, hechos confirmados y datos simulados cuando corresponda
- **AND** el periodo predeterminado es el mes actual en horario peruano y admite filtros de fecha y tipo de partida
- **AND** el panel presenta solicitudes, entregas, cumplimiento, tiempo promedio, recaudación bruta, devoluciones y neta simuladas por periodo, y separa el estado actual de expedientes activos, vencidos y carga laboral

#### Scenario: Supervisión y reasignación por el contrato vigente

- **WHEN** se consulta una asignación o se solicita reasignación desde el panel
- **THEN** la consulta comprueba el ámbito de acceso y solo una reasignación autorizada con motivo y revisión vigente puede cambiar al responsable
- **AND** la reasignación conserva el plazo original y su auditoría

#### Scenario: Relevar al firmante de una preparación vigente

- **WHEN** el despacho detecta una firma pendiente cuyo firmante fue deshabilitado o perdió la capacidad vigente
- **THEN** un firmante elegible distinto del preparador puede asumir la misma emisión, con auditoría del relevo y su motivo
- **AND** si no existe sustituto, la preparación permanece pendiente y cada supervisor administrativo autorizado recibe como máximo un aviso por preparación
- **AND** se conservan preparación, integridad, historial, pago, cupo y plazo original

#### Scenario: Recuperar una firma pendiente de publicación

- **WHEN** se releva al firmante con una aprobación reservada o un archivo final verificado pendiente de publicación
- **THEN** el sustituto reanuda el intento original con su misma clave, revalida la aptitud, versión e integridad y recupera el archivo pendiente mediante el flujo vigente
- **AND** el control transaccional serializa despacho, recuperación y publicación, conserva la aprobación original y evita duplicar la emisión o alterar documentos ya publicados

### Requirement: Consultar finanzas e incidencias sin facultades operativas

El panel SHALL limitar las consultas de pagos, devoluciones e incidencias de comunicaciones a administradores con capacidad vigente, con filtrado y paginación en servidor. SHALL proteger los registros financieros y omitir códigos privados, adjuntos, credenciales y datos personales innecesarios (RF-08/13/29, RN-40/43).

#### Scenario: Consulta administrativa paginada

- **WHEN** un administrador autorizado consulta hechos financieros o incidencias de comunicaciones
- **THEN** obtiene una página ordenada de estados y resultados efectivos del módulo propietario con datos mínimos

#### Scenario: Acceso sin permiso o intento de mutación financiera

- **WHEN** se accede directamente a una consulta sin capacidad vigente o se intenta cambiar un registro financiero desde el panel
- **THEN** se rechaza la operación y se preserva el registro, la separación de funciones y el historial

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

### Requirement: Presentar los indicadores administrativos de forma accesible

El panel SHALL presentar en tarjetas y gráficos accesibles los agregados administrativos existentes, con filtros por periodo y tipo de partida, sin alterar sus fuentes, definiciones o cálculos (RF-08, RF-09, RN-44, RF-30).

#### Scenario: Indicadores de periodo y carga actual

- **WHEN** el personal con capacidad vigente abre el panel y aplica filtros válidos
- **THEN** ve solicitudes, entregas publicadas, entregas dentro del plazo, tiempo promedio, recaudación bruta simulada, devoluciones completadas, recaudación neta simulada, expedientes activos y activos vencidos
- **AND** se distinguen los valores del periodo y el estado actual, con valores y unidades accesibles equivalentes a cada gráfico
- **AND** el anillo financiero muestra devoluciones y neto como partes de la recaudación bruta cuando el conjunto admite proporciones. Las tarjetas conservan los importes reales en los demás casos

#### Scenario: Periodo sin movimientos o capacidad revocada

- **WHEN** un periodo carece de movimientos, un cálculo carece de denominador o la cuenta pierde acceso
- **THEN** se distingue el cero válido de la falta de evidencia aplicable y el panel evita valores indefinidos
- **AND** la consulta de una cuenta sin capacidad vigente queda denegada sin devolver agregados

### Requirement: Facilitar el alta municipal con plantillas de selección

El alta SHALL permitir preseleccionar los permisos vigentes del perfil y mostrar un resumen. La delegación SHALL requerir una elección explícita y el servidor SHALL aplicar las políticas y el alcance vigentes (RF-12, RF-29).

#### Scenario: Selección asistida y validación efectiva

- **WHEN** un administrador elige un perfil al crear una cuenta municipal
- **THEN** el formulario preselecciona los permisos del perfil, conserva la personalización en una sección avanzada y deja la delegación sin asignación automática
- **AND** el servidor valida todo lo enviado y las cuentas existentes conservan su configuración hasta el guardado autorizado

### Requirement: Comunicar resultados de la gestión municipal

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-001, HAL-002, HAL-005, HAL-006).

#### Scenario: Operación de personal y aviso de revocación

- **WHEN** una operación de alta, edición, permisos o acceso obtiene un resultado
- **THEN** la interfaz MUST comunicar el resultado efectivo y advertir que tras un cambio de permisos se debe iniciar sesión nuevamente, conservando el control de delegación y revocación

#### Scenario: Confirmación visible en la redirección de la operación

- **WHEN** el administrador sigue la redirección de un alta, una edición o una solicitud de acceso aceptada por SMTP, o la persona municipal completa la activación
- **THEN** el destino MUST mostrar un aviso de éxito accesible de un solo uso, ligado a la operación y, cuando corresponde, a la cuenta gestionada
- **AND** la interfaz MUST distinguir un rechazo o resultado incierto del transporte de su aceptación

### Requirement: Identificar trabajadores en la reasignación administrativa

La supervisión administrativa SHALL identificar de forma accesible a los trabajadores elegibles para reasignación (USAB-01).

#### Scenario: Selector de trabajadores disponibles

- **WHEN** un administrador autorizado abre la reasignación de un expediente con trabajadores elegibles
- **THEN** el selector etiquetado «Trabajador disponible» MUST mostrar el nombre completo junto al usuario institucional, o solo el usuario cuando falte el nombre
- **AND** el valor enviado sigue siendo el identificador interno. Se conservan la elegibilidad, los permisos, las validaciones y la auditoría de la reasignación

### Requirement: Identificar actores y responsables en las consultas administrativas

Las consultas autorizadas SHALL mostrar identidades institucionales comprensibles sin alterar los registros de auditoría ni las reglas de supervisión (USAB-02 y USAB-03).

#### Scenario: Actor y referencia técnica en la bitácora

- **WHEN** una persona con permiso de auditoría consulta la bitácora
- **THEN** se muestra el nombre completo y usuario institucional disponibles, o el usuario si falta el nombre
- **AND** los eventos del sistema y anónimos se identifican como tales. Se mantiene una etiqueta neutral para identidades reservadas o no disponibles y la referencia técnica segura junto a la correlación
- **AND** el filtro acepta coincidencias exactas por nombre, usuario o identificador municipal, o por referencia de auditoría, antes de paginar y sin resolver los datos personales de ciudadanos

#### Scenario: Nombre institucional del responsable vigente

- **WHEN** una persona autorizada consulta la carga actual y los expedientes activos
- **THEN** las tarjetas y la columna Responsable muestran la etiqueta institucional, con resolución por lote, manteniendo el agrupamiento, los identificadores y los plazos existentes
