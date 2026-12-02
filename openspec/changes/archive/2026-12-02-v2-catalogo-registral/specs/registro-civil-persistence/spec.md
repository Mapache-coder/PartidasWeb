# Delta — Persistencia del catálogo registral

## MODIFIED Requirements

### Requirement: Persistir expedientes y actas registrales

El sistema SHALL conservar identificadores estables, tipo, estado, titulares, fechas y referencia fuente cuando exista. El acta SHALL persistir con independencia del expediente. El índice SHALL admitir actas físicas sin archivo y preservar las relaciones históricas verificadas (RF-02/20, RN-20, PD-06/10).

#### Scenario: Crear expediente

- **WHEN** un ciudadano inicia una solicitud válida
- **THEN** el sistema crea un expediente único en estado Borrador o Pendiente de Pago y conserva la fecha UTC de creación

#### Scenario: Asociar acta a expediente

- **WHEN** se conserva o registra un vínculo permitido entre un acta y un expediente
- **THEN** ambos recursos existen, el vínculo conserva sus identificadores y se rechazan referencias inexistentes

#### Scenario: Indexar un acta física independiente

- **WHEN** el personal con concesión registra un acta física con clave válida y sin archivo ni expediente
- **THEN** se guarda un registro indexado independiente y queda disponible para consulta según su visibilidad

#### Scenario: Preservar datos en la transición

- **WHEN** se migra un catálogo heredado con actas y expedientes asociados
- **THEN** se conservan los identificadores, asociaciones verificadas y los historiales de ambos contextos, y las colisiones o asociaciones ambiguas requieren revisión antes de consolidar el cambio

### Requirement: Prevenir duplicidad de actas

El sistema SHALL impedir duplicados exactos por tipo, número normalizado y año. La normalización SHALL quitar espacios Unicode exteriores, incluidos tabuladores, y comparar sin distinción de mayúsculas con el criterio SQL del catálogo, conservando el número almacenado al migrar. El sistema SHALL advertir coincidencias de titulares o DNI al personal autorizado (RF-17, RN-20/23, CP-17).

#### Scenario: Duplicado exacto

- **WHEN** se intenta confirmar un acta con la misma identidad compuesta de un registro existente
- **THEN** la persistencia rechaza la operación, mantiene el estado previo y registra un rechazo auditable con referencia segura al expediente si la operación ya estaba asociada a uno

#### Scenario: Coincidencia potencial

- **WHEN** titulares o DNI normalizados coinciden con otro registro aunque la identidad compuesta sea diferente
- **THEN** el personal autorizado recibe una alerta para revisión sin bloqueo ni fusión automáticos

#### Scenario: Altas concurrentes de la misma clave

- **WHEN** dos operaciones autorizadas guardan simultáneamente la misma clave registral
- **THEN** como máximo una se confirma y la otra recibe un conflicto de duplicidad sin escrituras parciales

## ADDED Requirements

### Requirement: Conservar originales digitales privados y versionados

El sistema SHALL conservar cada versión inmutable de un original en almacenamiento privado y su procedencia, hash, datos de control y estado en SQL. SHALL distinguir carga, verificación y aptitud y SHALL mantener como máximo una versión vigente por acta (RF-20, RN-09/22, CP-20, DEC-11).

#### Scenario: Cargar un original

- **WHEN** el personal autorizado presenta un archivo que cumple las validaciones de carga e integridad
- **THEN** se confirma una versión privada pendiente de verificación con origen, actor interno, fecha, tamaño y hash, sin otorgar aptitud automática

#### Scenario: Verificar y clasificar aptitud

- **WHEN** se revisa la correspondencia registral, legibilidad, completitud e integridad del archivo
- **THEN** se conserva la decisión, el actor, la fecha y el motivo cuando corresponda, y solo una versión vigente verificada e íntegra marcada como apta se presenta como apta al consumidor autorizado

#### Scenario: Sustituir una versión

- **WHEN** una candidata verificada se publica como vigente con autorización y versión esperada
- **THEN** sustituye a la anterior en forma atómica, conserva su historial y una sustitución concurrente obsoleta se rechaza

#### Scenario: Archivo ausente, inválido o alterado

- **WHEN** el archivo es inválido o no se recupera, el hash discrepa o falla la confirmación de metadatos
- **THEN** se bloquea el uso de la versión afectada, se conserva el último estado confirmado y el resultado queda auditable sin exponer el archivo ni su referencia privada

### Requirement: Reproducir el catálogo ficticio de demostración

La preparación inicial SHALL reproducir 134 actas ficticias en un ambiente aislado. Sus 100 PDF SHALL existir como archivos privados marcados sin valor oficial. La preparación SHALL permitir una ampliación configurada a 1.000 actas conservando claves y clasificación (PD-06, CP-02/17/20).

#### Scenario: Repetir generación y carga

- **WHEN** se ejecuta la preparación dos veces con la misma versión y semilla
- **THEN** se reproducen claves, recuentos, estados y hashes y una segunda carga no duplica ni sobrescribe registros ajenos a la fixture

#### Scenario: Distribución aprobada

- **WHEN** se inspecciona la fixture completa
- **THEN** hay 93 digitalizadas aptas, 7 digitalizadas no aptas y 34 físicas indexadas sin archivo
