# registry-catalog-management Specification

## Purpose
Conservar los participantes y los datos históricos de las actas y controlar su mantenimiento, suspensión e importación con autorización explícita y trazabilidad.

## Requirements

### Requirement: Conservar participantes y datos históricos por acta

El catálogo SHALL conservar nombres históricos, DNI opcionales y el año del hecho cuando esté acreditado. SHALL representar ambos contrayentes del matrimonio cuando consten y conservar identificadores, relaciones e historial del acta (RF-02/17/33).

#### Scenario: Matrimonio con dos contrayentes

- **WHEN** el acta de matrimonio identifica a dos contrayentes
- **THEN** conserva ambos nombres históricos y cada DNI disponible, manteniendo sus datos asociados al acta

#### Scenario: Registro heredado incompleto

- **WHEN** un acta histórica carece de DNI, año del hecho o datos de un contrayente
- **THEN** conserva los valores disponibles y sus relaciones, sin inventar identidades ni inferir el año del hecho a partir del año registral

#### Scenario: Corregir un participante con historial

- **WHEN** el personal autorizado confirma una corrección válida de participante sobre la versión vigente del acta
- **THEN** se guarda la nueva revisión del participante junto con la corrección del acta y se conserva la revisión anterior
- **AND** una versión obsoleta no crea una revisión ni modifica el acta

#### Scenario: Formularios y detalle según el tipo de partida

- **WHEN** el personal autorizado crea, edita o consulta el detalle de un acta
- **THEN** nacimiento y defunción muestran un titular y matrimonio muestra ambos contrayentes según los datos acreditados
- **AND** los formularios de alta y edición exigen ambos nombres para matrimonio antes de enviar, mantienen el DNI opcional y excluyen los campos secundarios al cambiar a nacimiento o defunción
- **AND** el servidor exige los participantes aplicables para nuevas escrituras, rechaza combinaciones inválidas y conserva los datos históricos sin eliminar ni inferir información

### Requirement: Administrar registros existentes con capacidad vigente

El sistema SHALL exigir capacidad explícita para incorporar actas existentes y corregir, suspender o rehabilitar registros. SHALL comprobar versión y motivo y conservar expedientes, historial y documentos emitidos. Una suspensión SHALL bloquear nuevas solicitudes y habilitar solo el cierre impagado acreditado.

#### Scenario: Corrección o cambio de elegibilidad

- **WHEN** el personal autorizado confirma una incorporación, corrección, suspensión o rehabilitación con datos vigentes
- **THEN** se aplica el cambio registral permitido y se registra actor, fecha, acción, resultado y motivo
- **AND** se preservan las relaciones, hechos de trámite, originales y documentos ya emitidos

#### Scenario: Cuenta sin capacidad o versión obsoleta

- **WHEN** la concesión fue revocada o un cambio concurrente vuelve obsoleta la versión
- **THEN** se rechaza la operación sin modificar el registro ni exponer sus datos privados

#### Scenario: Suspensión con órdenes impagadas o inciertas

- **WHEN** un acta se suspende mientras tiene órdenes o reservas en curso
- **THEN** el servidor deniega cobros nuevos y permite cerrar impagadas solo después de acreditar ausencia definitiva de pago
- **AND** las operaciones inciertas conservan su evidencia y cupo y siguen las reglas vigentes de conciliación y devolución

#### Scenario: Suspensión con expedientes pagados

- **WHEN** un expediente pagado se vincula a un acta suspendida
- **THEN** queda en revisión registral y se bloquean preparación automática y nuevas emisiones hasta resolver la incidencia
- **AND** el pago, el plazo original, el historial, las preparaciones y los documentos emitidos se preservan
- **AND** la suspensión y un evento de revisión por cada expediente pagado con cupo ocupado se guardan en una sola transacción

#### Scenario: Reintento o retroceso de una suspensión

- **WHEN** dos operaciones intentan suspender la misma revisión o falla la escritura de auditoría
- **THEN** solo la transición confirmada genera los eventos correspondientes, sin duplicarlos al reintentar
- **AND** si se revierte la transacción, el acta y los eventos conservan su estado anterior

#### Scenario: Catálogo filtrado por tipo, disponibilidad documental y estado registral

- **WHEN** el personal con capacidad vigente filtra por tipo de acta, presencia de original digital vigente, estado registral habilitado o suspendido, o una combinación de estos criterios
- **THEN** SQL Server aplica los filtros antes de materializar y conserva los criterios en el listado y sus páginas posteriores
- **AND** la disponibilidad se deriva de la versión vigente y el estado registral de la suspensión del acta, incluso sin expediente y sin duplicar datos ni alterar la aptitud

#### Scenario: Paginación acotada del catálogo

- **WHEN** se abre el catálogo autorizado, se aproxima el usuario al final con más resultados disponibles o usa «Cargar más»
- **THEN** SQL Server devuelve lotes de 25 registros salvo el último, en orden estable con desempate único y filtros conservados, sin materializar el catálogo completo
- **AND** ambos disparadores comparten una sola petición activa, descartan continuaciones y respuestas con filtros obsoletos y evitan filas duplicadas
- **AND** la alternativa manual permite avanzar con teclado y el servidor comprueba la capacidad en cada petición sin renovar la sesión mediante carga automática

#### Scenario: Error, alternativa manual o fin de listado

- **WHEN** se solicita un lote, falla la carga, se alcanza el último lote o la carga por desplazamiento no está disponible
- **THEN** se comunica el estado, una falla recuperable admite reintento manual y el listado existente permanece visible
- **AND** «Cargar más» está disponible mientras queden resultados, y las peticiones de continuación se detienen al agotar el listado o perder autorización

### Requirement: Importar actas existentes con validación y confirmación

La importación SHALL admitir Excel `.xlsx` y CSV UTF-8 con plantillas y columnas documentadas. SHALL disponer de límites configurables de 1.000 filas y 10 MB por archivo, validación previa, confirmación autorizada y reporte por fila. SHALL omitir duplicados y someter los PDF a revisión privada de aptitud.

#### Scenario: Validar un lote antes de confirmar

- **WHEN** el operador presenta un lote admitido para revisión
- **THEN** la previsualización clasifica filas válidas, inválidas y duplicadas sin escribir nuevas actas

#### Scenario: Confirmar solo claves nuevas

- **WHEN** un operador con capacidad vigente confirma el lote validado
- **THEN** la persistencia conserva la unicidad del catálogo incluso frente a altas concurrentes y el reporte identifica incorporaciones, omisiones y errores
- **AND** un reintento no duplica actas y los PDF incorporados no se consideran aptos hasta superar la revisión autorizada

#### Scenario: Fórmulas, macros o identidades inconsistentes

- **WHEN** un archivo contiene fórmulas, macros, partes manipuladas o inconsistencias de identidad
- **THEN** se rechazan estructuras o filas inseguras sin ejecutar su contenido y se reportan inconsistencias válidas para revisión sin fusionar personas

#### Scenario: Coordenadas Excel incoherentes

- **WHEN** un libro contiene índices de fila inválidos o repetidos, celdas duplicadas o referencias que no corresponden a la fila declarada
- **THEN** se rechaza el libro antes de emitir una confirmación o escribir actas, incluidas las incoherencias en celdas vacías

### Requirement: Auditar accesos y cambios del catálogo con datos mínimos

El sistema SHALL auditar búsquedas autenticadas, mantenimiento, importaciones y descargas autorizadas. SHALL reutilizar los registros vinculados para identificar solicitante y fechas de solicitud, pago y emisión, y proteger los datos personales y las referencias privadas.

#### Scenario: Trazabilidad del recorrido del acta

- **WHEN** personal autorizado consulta la trazabilidad o un ciudadano autorizado descarga una emisión
- **THEN** se pueden correlacionar el solicitante, los hitos existentes y la fecha de la descarga autorizada
- **AND** los registros de las operaciones excluyen DNI, nombres, contenidos de archivos y secretos innecesarios

### Requirement: Buscar actas mediante filtros institucionales

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-015).

#### Scenario: Número y año combinados con paginación

- **WHEN** el personal autorizado filtra por número de acta o año de inscripción
- **THEN** la consulta MUST mantener estos criterios durante la paginación SQL y permitir combinarlos con los filtros existentes
