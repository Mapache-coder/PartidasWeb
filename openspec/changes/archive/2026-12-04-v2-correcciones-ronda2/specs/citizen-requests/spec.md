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

#### Scenario: Confirmar datos registrales y tarifa

- **WHEN** el ciudadano con sesión completa selecciona una coincidencia elegible obtenida por tipo, DNI y año del hecho
- **THEN** antes del alta ve tipo, número, año del hecho, año de inscripción, tarifa y nombres autorizados, incluidos ambos contrayentes cuando corresponda
- **AND** el servidor vincula la selección a la cuenta, sesión y acta y revalida las condiciones al confirmar

#### Scenario: Intento sin selección autorizada

- **WHEN** se invoca el alta por número y año registral, por una ruta histórica, con un identificador sin selección válida o con una selección ajena u obsoleta
- **THEN** se rechaza de forma segura sin crear expediente, ocupar cupo ni emitir orden de pago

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

#### Scenario: Mostrar activas, recientes y archivadas

- **WHEN** el solicitante consulta sus trámites en un instante UTC determinado
- **THEN** la vista distingue las activas y recientes de las cerradas sin pago hace al menos 24 horas y las entregadas hace al menos 90 días
- **AND** los umbrales se calculan desde los hechos de cierre definitivo y publicación durable y se conservan historial, avisos y descargas autorizadas en todos los grupos

#### Scenario: Expediente sin fecha fiable u obligación financiera pendiente

- **WHEN** falta evidencia fiable de cierre o publicación en un expediente heredado, o siguen pendientes cupos u obligaciones financieras
- **THEN** el expediente permanece en una vista vigente sin inferir fechas de cierre a partir de la migración o de cambios posteriores
- **AND** una conciliación tardía puede devolver la visibilidad vigente sin reabrir el estado terminal ni recrear cupos

#### Scenario: Cupos, titulares y plazos del propietario

- **WHEN** el ciudadano con sesión completa consulta su seguimiento
- **THEN** se muestran los cupos disponibles a partir de las ocupaciones persistidas, el estado y los nombres autorizados, incluidos ambos contrayentes cuando corresponda
- **AND** se distingue la reserva para pago del tiempo restante del plazo original de 48 horas desde el pago confirmado, con persistencia UTC y presentación en horario peruano

#### Scenario: Consultas automáticas del estado de pago

- **WHEN** el navegador consulta automáticamente el estado del pago virtual
- **THEN** se valida sesión completa y propiedad en cada consulta y se devuelve solo el estado persistido autorizado
- **AND** la consulta no registra actividad ni amplía ni renueva la vigencia de la sesión y cesa al perder autorización

#### Scenario: Ocultar el contador cuando ya no se espera emisión

- **WHEN** el propietario consulta una solicitud entregada, declarada no viable, en devolución o devuelta
- **THEN** el seguimiento omite el tiempo restante de emisión y conserva las fechas y hechos históricos sin alterar plazos ni indicadores
