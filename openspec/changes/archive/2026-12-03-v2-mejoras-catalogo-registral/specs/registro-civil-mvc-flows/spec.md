# Consulta registral

## MODIFIED Requirements

### Requirement: Consultar públicamente existencia de actas indexadas

El portal SHALL consultar gratuitamente la existencia indexada por tipo, número y año completos. La respuesta pública SHALL limitarse a existencia visible y orientación, separada de la consulta de emisión. El límite inicial SHALL ser configurable con 30 consultas por minuto por IP como valor predeterminado (RF-02, RN-01/19/21, PER-01, CP-02).

#### Scenario: Coincidencia indexada visible

- **WHEN** una persona presenta un criterio permitido que coincide con un acta indexada y autorizada para consulta
- **THEN** obtiene solo el resultado mínimo, aun si existe un original privado, sin titulares, DNI, ubicación física, estado de aptitud, identificadores internos, archivos ni enlaces privados

#### Scenario: Sin coincidencia visible

- **WHEN** no existe coincidencia indexada visible o el acta está restringida
- **THEN** la misma respuesta orienta a revisar los criterios o contactar a Registro Civil sin afirmar inexistencia física ni iniciar solicitudes o pagos

#### Scenario: Criterios inválidos o consultas masivas

- **WHEN** los criterios son inválidos, incompletos o exceden los límites aplicables
- **THEN** el servidor rechaza la consulta sin suministrar datos registrales privados ni un listado que facilite enumeración

#### Scenario: Búsqueda autenticada aislada de la pública

- **WHEN** se intenta usar DNI o acceder a datos de titulares por la consulta pública, aun con una sesión iniciada
- **THEN** la consulta pública devuelve solo su respuesta mínima para criterios válidos y rechaza criterios ajenos sin exponer información adicional

## ADDED Requirements

### Requirement: Consultar catálogos con sesión ciudadana completa

El flujo autenticado SHALL admitir búsqueda por tipo, DNI y año del hecho o por tipo, número y año registral. SHALL comprobar autorización conforme a la política ficticia antes de mostrar titulares, limitar la búsqueda por DNI a 10 consultas por minuto y 100 por hora por cuenta como valores configurables y proteger contra abuso por origen (RF-02/12/13/33).

#### Scenario: Buscar por cualquiera de los contrayentes

- **WHEN** un ciudadano autorizado busca un DNI válido y el año del hecho
- **THEN** puede encontrar coincidencias por cualquiera de los contrayentes y distinguir múltiples actas mediante sus datos autorizados

#### Scenario: Localizar un acta sin DNI por su clave

- **WHEN** un ciudadano autorizado consulta por tipo, número y año registral
- **THEN** se comprueba la clave normalizada y se proyectan solamente los datos permitidos, incluso para un acta histórica sin DNI

#### Scenario: Sesión insuficiente, autorización revocada o límite superado

- **WHEN** la sesión está incompleta, el acceso al titular está denegado o la consulta excede su límite
- **THEN** el servidor restringe la respuesta sin revelar nombres, DNI, referencias privadas ni resultados utilizables para enumeración
- **AND** la bitácora conserva actor, correlación y resultado sin guardar los criterios sensibles
