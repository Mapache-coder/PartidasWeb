# Vista previa privada en atención

## MODIFIED Requirements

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
