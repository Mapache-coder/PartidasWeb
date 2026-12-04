# Spec Delta

## MODIFIED Requirements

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
