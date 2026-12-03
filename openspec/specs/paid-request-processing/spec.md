# paid-request-processing Specification

## Purpose
Enrutar solicitudes pagadas, asignar revisión de forma durable y preparar documentos privados trazables para una etapa posterior de firma.

## Requirements

### Requirement: Enrutar solicitudes con pago confirmado

M03 SHALL procesar solo solicitudes con pago ordinario confirmado y plazo registrado. SHALL distinguir acta física, original digital no apto u original verificado y apto. Solo el último SHALL pasar directamente a preparación con una versión privada recuperable (RF-05/20/22, RN-07/22).

#### Scenario: Ruta directa apta

- **WHEN** una solicitud pagada corresponde a un original vigente, verificado y apto que puede recuperarse íntegro
- **THEN** se registra la referencia versionada para preparación sin tarea manual ordinaria

#### Scenario: Ruta de atención manual

- **WHEN** una solicitud pagada corresponde a un acta física o a un original sin verificación o aptitud suficiente
- **THEN** se registra una tarea durable para atención manual

#### Scenario: Pago pendiente, incierto o excepcional

- **WHEN** falta confirmación ordinaria, el pago está incierto o está en conciliación excepcional sin habilitación de trámite
- **THEN** no se crea tarea de atención ni documento preparado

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

### Requirement: Proteger documentos y preparar versiones trazables

La aplicación SHALL limitar la recuperación, carga y revisión de PDF privados al operador autorizado con asignación vigente. SHALL preservar originales y versiones y vincular el documento preparado a una versión exacta, hash y referencia recuperable para la futura firma (RF-12/20/22, RN-20/22).

#### Scenario: Acceso directo ajeno o permiso revocado

- **WHEN** se solicita una acción o archivo de un expediente ajeno, sin asignación vigente o sin autorización actual
- **THEN** el servidor deniega el acceso sin revelar referencias privadas ni escribir cambios

#### Scenario: Carga y revisión conservan el historial

- **WHEN** el trabajador asignado registra un PDF válido y revisa la versión autorizada
- **THEN** se conserva el original anterior y se registran procedencia, hash y resultado en una versión nueva cuando corresponda
- **AND** se validan formato, estructura y tamaño configurable y el personal autorizado verifica legibilidad, completitud y correspondencia antes de declarar aptitud

#### Scenario: Preparación con versión vigente

- **WHEN** se prepara el documento desde un original verificado y apto con revisión vigente
- **THEN** se guarda la referencia íntegra y versionada para firma posterior, sin firmar ni publicar

#### Scenario: Conflicto o fallo de archivo

- **WHEN** la revisión es obsoleta o falla la escritura o verificación del PDF
- **THEN** se conserva la versión confirmada y el fichero fallido no queda disponible para preparación

#### Scenario: Revalidar la preparación entregada al módulo de firma

- **WHEN** un consumidor autorizado recupera una preparación y su versión exacta sigue vigente, verificada, apta e íntegra
- **THEN** se recuperan los bytes y se comprueba su SHA-256 bajo el bloqueo SQL de lectura, y se devuelven la referencia y las revisiones verificadas

#### Scenario: Invalidar y volver a preparar

- **WHEN** el original preparado está observado, sustituido, indisponible o alterado
- **THEN** se deniega su referencia, se registra el resultado y se devuelve el expediente a cola para nueva preparación autorizada
- **AND** se conservan el historial, el pago, el cupo y el plazo original y las lecturas concurrentes no duplican la invalidación

#### Scenario: Vista previa privada del trabajador asignado

- **WHEN** un trabajador autorizado solicita ver un PDF de un expediente asignado
- **THEN** el servidor comprueba su asignación vigente, el vínculo entre acta y versión solicitada y la integridad del archivo antes de mostrarlo dentro del portal
- **AND** se auditan accesos y denegaciones, y una asignación perdida o revocada impide accesos posteriores sin exponer archivos públicamente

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

### Requirement: Evaluar y confirmar una imposibilidad definitiva de emisión

M03 SHALL reutilizar atención, supervisión y subsanación para registrar propuesta, motivo, evidencia privada y evaluación administrativa con capacidad vigente y revisión actual. SHALL distinguir una incidencia subsanable de una imposibilidad definitiva acreditada y persistir esta última como hecho trazable solo tras resolver cualquier incertidumbre de certificación (RF-05/12/13/23/31, CU-03/12, RN-30).

#### Scenario: Incidencia subsanable o evidencia insuficiente

- **WHEN** una incidencia admite subsanación, falta evidencia o la evaluación administrativa se deniega
- **THEN** se conserva el historial y se usa el recorrido de revisión existente. No se declara imposibilidad definitiva ni se generan devolución, cierre financiero ni aviso definitivo

#### Scenario: Decisión definitiva autorizada

- **WHEN** la administración autorizada confirma motivo y evidencia acreditados, con revisión actual, certificación resuelta y sin emisión incompatible
- **THEN** se confirma un hecho durable e idempotente y se conservan plazo original, pago, cupo, historial e integridad documental
- **AND** la propuesta requiere trabajador asignado y uno de los cuatro motivos ordinarios vigentes. La decisión requiere `ResolverImposibilidadEmision`
- **AND** M04 recibe el vínculo si procede una evaluación por cobro acreditado, y M06 recibe el hecho para avisar al propietario. La decisión por sí sola no libera cupos ni autoriza o ejecuta devoluciones

#### Scenario: Confirmación no autorizada u obsoleta

- **WHEN** un actor sin capacidad vigente intenta declarar la imposibilidad o compiten revisiones de la misma propuesta
- **THEN** las guardas de autorización y transacción impiden estados incompatibles y conservan un único resultado definitivo auditable
