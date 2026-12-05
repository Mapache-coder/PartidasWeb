## ADDED Requirements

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
