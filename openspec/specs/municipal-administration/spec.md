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
