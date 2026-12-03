# Solicitudes y titulares

## MODIFIED Requirements

### Requirement: Registrar una solicitud ciudadana sobre un acta existente

M03 SHALL registrar una copia por solicitud con sesión ciudadana completa, confirmación de datos y referencia a un acta indexada elegible, propia o de terceros permitidos. SHALL derivar el solicitante de la sesión, conservar el importe histórico de 13.40 PEN calculado en servidor y evitar modificaciones al catálogo (RF-03/33, RN-01 a RN-06, RN-16/20/21/24).

#### Scenario: Solicitud propia o de tercero permitido

- **WHEN** el ciudadano con sesión completa confirma los datos de un acta elegible y obtiene cupo
- **THEN** se crea un expediente propio en SOL-PENDIENTE-PAGO para una copia, con tarifa de 13.40 PEN y el identificador del acta existente
- **AND** el solicitante se identifica por separado del titular y el alta no crea ni modifica actas

#### Scenario: Acta no elegible

- **WHEN** el acta no existe en el catálogo, no está indexada o está restringida para ese acceso
- **THEN** se rechaza el alta sin crear expediente, reserva ni orden de pago

#### Scenario: Reintento de la misma confirmación

- **WHEN** el ciudadano repite el alta con la misma clave idempotente y los mismos datos
- **THEN** obtiene el expediente ya registrado sin ocupar otro cupo

#### Scenario: Selección de un acta suspendida o de tercero no autorizado

- **WHEN** el ciudadano confirma una selección previa que dejó de ser elegible o intenta solicitar una partida de tercero fuera del ámbito autorizado
- **THEN** el servidor revalida el acceso y la versión al registrar y rechaza la operación sin ocupar cupo ni crear un expediente o una orden
- **AND** la suspensión no cambia el historial, el plazo ni los documentos emitidos de expedientes existentes

### Requirement: Restringir el seguimiento de solicitudes a su propietario

El seguimiento ciudadano SHALL aplicar sesión completa y control de propiedad en listado, detalle y accesos directos, incluidos expedientes solicitados para terceros (PD-01/05, RF-11/33, RN-16/17).

#### Scenario: Seguimiento propio

- **WHEN** un ciudadano con sesión completa consulta sus solicitudes
- **THEN** obtiene solo los expedientes en los que consta como solicitante con estado, historial y plazo disponibles

#### Scenario: Sesión incompleta o expediente ajeno

- **WHEN** una sesión incompleta o revocada intenta consultar expedientes o el ciudadano accede directamente a un expediente ajeno
- **THEN** el servidor deniega el acceso sin exponer información del expediente

#### Scenario: Titulares visibles con autorización vigente

- **WHEN** el solicitante autorizado abre un trámite propio con autorización vigente para consultar los titulares
- **THEN** el seguimiento muestra los nombres históricos completos permitidos e identifica al solicitante por separado
- **AND** si la autorización sobre los titulares no está vigente, el trámite continúa visible para su propietario sin esos datos
