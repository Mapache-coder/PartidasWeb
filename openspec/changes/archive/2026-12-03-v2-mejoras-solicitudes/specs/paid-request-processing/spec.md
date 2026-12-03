# Cola y subsanación interna

## MODIFIED Requirements

### Requirement: Asignar atención manual según prioridad y carga

El despacho SHALL priorizar por proximidad al vencimiento y elegir a un trabajador activo, disponible y autorizado por menor carga activa y mayor tiempo sin asignación. SHALL preservar la cola sin candidato y garantizar una asignación activa por solicitud y etapa (PD-01, RF-21/23/29, RN-28/29).

#### Scenario: Selección y prioridad

- **WHEN** hay solicitudes pagadas en cola y hay trabajadores elegibles
- **THEN** se prioriza el vencimiento más próximo y se elige al trabajador con menos expedientes asignados sin preparación finalizada, con desempate por mayor tiempo sin asignación y luego por identificador interno estable

#### Scenario: Cola persistente

- **WHEN** no hay trabajador habilitado, disponible y con rol y permiso vigentes
- **THEN** la tarea permanece recuperable en cola con su plazo original

#### Scenario: Despacho y asignación concurrentes

- **WHEN** dos ejecutores intentan asignar la misma tarea o seleccionar personal usando la misma carga
- **THEN** SQL revalida tarea, candidato y carga antes de confirmar y conserva como máximo una asignación activa por solicitud y etapa

#### Scenario: Despacho inmediato y revisión periódica

- **WHEN** se confirma un pago ordinario o transcurren 60 segundos hasta la siguiente revisión de cola
- **THEN** se despacha de forma recuperable por vencimiento con las guardas de pago y asignación vigentes

#### Scenario: Reasignación autorizada

- **WHEN** un administrador con permiso explícito propone un trabajador elegible e indica motivo y revisión vigente
- **THEN** la reasignación se confirma una sola vez y conserva en auditoría el actor, el motivo y el resultado

#### Scenario: Avisar al administrador cuando no hay personal elegible

- **WHEN** el despacho detecta un expediente pagado en atención manual sin trabajador elegible
- **THEN** mantiene la cola persistente y registra un aviso institucional idempotente para el administrador supervisor autorizado mediante M06
- **AND** la recuperación o asignación posterior conserva el plazo y la prioridad originales

### Requirement: Conservar el plazo y auditar la atención

M03 SHALL preservar la fecha límite de 48 horas consecutivas y los hitos de 24 y 36 horas calculados desde el pago confirmado, y auditar asignaciones, accesos, revisiones y resultados con correlación y datos mínimos (PD-03, RF-13/23, RN-08/31/40).

#### Scenario: Plazo y hitos tras cambios operativos

- **WHEN** el trámite entra en cola, se asigna, revisa, digitaliza o vence
- **THEN** el plazo y los hitos se calculan desde el instante original y el vencimiento no cancela automáticamente el trámite

#### Scenario: Auditoría de resultado efectivo

- **WHEN** se confirma, deniega o falla una acción de despacho o revisión
- **THEN** la auditoría conserva el resultado, actor, instante y correlación sin datos de titular ni contenido del PDF

#### Scenario: Evaluar hitos sin cambiar la atención

- **WHEN** M06 consulta un hito de una solicitud pagada para generar una alerta o escalamiento
- **THEN** usa la confirmación y el plazo originales de M03, revalida que el expediente siga abierto y deduplica el aviso según `workflow-notifications`
- **AND** ninguna comunicación altera el plazo ni cancela la atención

#### Scenario: Registrar y resolver una subsanación interna

- **WHEN** el responsable asignado con permiso vigente registra o resuelve una observación interna sobre un trámite pagado
- **THEN** el servidor exige motivo y revisión vigente, conserva historial, documentos y auditoría y permite continuar solo con la preparación elegible
- **AND** los intentos ajenos, obsoletos o concurrentes no sobrescriben cambios confirmados ni reinician plazo, cupo o hitos de notificación

#### Scenario: Sustituir un PDF previamente preparado

- **WHEN** una subsanación afecta el PDF preparado para firma
- **THEN** bajo el bloqueo compartido se comprueba la publicación durable y se resuelve cualquier intento pendiente antes de sustituir la versión
- **AND** los intentos sin publicación se invalidan conservando su evidencia y el nuevo PDF requiere una revisión de aptitud de la versión vigente y una aprobación de un firmante distinto del preparador
- **AND** una versión observada, sustituida o sin revisión de aptitud no es certificable y los documentos ya publicados se conservan intactos
