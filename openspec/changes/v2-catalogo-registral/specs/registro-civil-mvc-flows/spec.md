# Delta — Flujos MVC del catálogo registral

## MODIFIED Requirements

### Requirement: Restringir el mantenimiento del catálogo registral

La aplicación SHALL exigir una concesión explícita de mantenimiento al personal autorizado para abrir formularios de alta o edición y guardar cambios en el catálogo. Una escritura SHALL requerir protección antifalsificación y permiso vigente sobre la operación, incluso fuera de la navegación visible (RF-12, PER-21, PER-22).

#### Scenario: Mantenimiento de acta autorizado

- **WHEN** el personal con permiso explícito presenta una operación válida dentro de su alcance, con antifalsificación y versión vigente cuando corresponde
- **THEN** el servidor permite el alta o edición y registra el resultado de negocio

#### Scenario: Acceso directo al mantenimiento sin permiso

- **WHEN** un usuario anónimo, un ciudadano o un perfil institucional sin concesión accede directamente al alta o edición
- **THEN** el servidor bloquea formularios y guardados sin leer detalles privados ni mutar el catálogo

#### Scenario: Permiso o versión dejan de ser válidos

- **WHEN** se presenta un guardado después de perder el permiso aplicable o sobre una versión que ya fue modificada
- **THEN** el servidor rechaza la escritura sin sobrescribir cambios confirmados

#### Scenario: Escritura sin antifalsificación válida

- **WHEN** una cuenta con permiso de mantenimiento envía una escritura sin la protección antifalsificación exigida
- **THEN** el servidor rechaza la petición antes de cualquier efecto sobre el catálogo

#### Scenario: Operación sobre un original privado

- **WHEN** se solicita leer, cargar, verificar o sustituir un original
- **THEN** el servidor comprueba el permiso específico y el recurso, exige versión vigente cuando aplica y antifalsificación en escrituras, y deniega sin revelar el archivo cuando falte alguna condición (RF-20, PER-23/24/25)

## ADDED Requirements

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
