# registro-civil-persistence Specification

## Purpose

Proporciona persistencia transaccional y auditable para expedientes, actas registrales y pagos del Registro Civil, manteniendo integridad, trazabilidad y prevención de duplicados.

## Requirements

### Requirement: Persistir expedientes y actas registrales

El sistema SHALL conservar identificadores estables, tipo, estado, titulares, fechas y referencia fuente cuando exista. El acta SHALL persistir independientemente del expediente, admitir actas físicas sin archivo y preservar relaciones históricas verificadas (RF-02/20, RN-20, PD-06/10). La solicitud SHALL referenciar un acta existente y admitir múltiples expedientes por acta con unicidad de ocupación activa por solicitante y acta (RF-03/33, PD-02).

#### Scenario: Crear expediente

- **WHEN** un ciudadano confirma una solicitud válida y obtiene cupo
- **THEN** el sistema crea un expediente único en SOL-PENDIENTE-PAGO, conserva la fecha UTC de creación y referencia el acta existente sin crearla ni modificarla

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

### Requirement: Mantener transiciones y concurrencia

El sistema SHALL aceptar únicamente transiciones de estado definidas y SHALL evitar que revisiones concurrentes sobrescriban cambios confirmados. SHALL persistir cola e historial y garantizar una asignación activa por solicitud y etapa (RF-21, RN-28/29).

#### Scenario: Transición inválida

- **WHEN** una solicitud intenta saltar a un estado no permitido
- **THEN** el sistema rechaza la transición y registra el motivo sin cambiar el estado anterior

#### Scenario: Conflicto de revisión

- **WHEN** dos operadores guardan cambios sobre la misma versión de un acta
- **THEN** el segundo guardado recibe un conflicto y debe recargar la versión vigente antes de continuar

#### Scenario: Persistir despacho sin asignación duplicada

- **WHEN** dos operaciones disputan la misma tarea pendiente
- **THEN** la confirmación conserva la unicidad, deja trazabilidad y permite recuperar la cola tras reinicio

#### Scenario: Confirmar publicación durable y liberar cupo

- **WHEN** una única emisión simulada íntegra y recuperable está lista para publicar
- **THEN** se confirma registro y efecto de cupo dentro de la misma transacción, sin modificar el plazo original
- **AND** los intentos incompletos siguen privados y pueden reconciliarse sin duplicar la emisión

### Requirement: Registrar auditoría de operaciones

El sistema SHALL registrar autenticaciones, cambios de estado, accesos a actas, integraciones y decisiones con actor interno o contexto anónimo, correlación, recurso permitido, fecha UTC y resultado efectivo. Los eventos de RF-13 en este cambio SHALL cubrir accesos protegidos, escrituras del catálogo y consultas públicas de emisión (RN-40, RNF-10, DEC-13).

#### Scenario: Operación exitosa auditada

- **WHEN** una operación protegida concluye correctamente y sus efectos, cuando correspondan, se confirman
- **THEN** la auditoría registra el éxito con la operación y la correlación, omitiendo secretos y datos innecesarios

#### Scenario: Operación fallida auditada

- **WHEN** se rechaza una operación por validación, autorización o integración
- **THEN** la auditoría registra el código seguro y el resultado efectivo sin confirmar cambios de negocio rechazados

#### Scenario: Denegación previa a la acción MVC

- **WHEN** la política de servidor bloquea una operación protegida antes de ejecutar el controlador
- **THEN** queda evidencia del rechazo con correlación y una referencia segura, sin revelar el recurso privado en la respuesta

#### Scenario: Rechazo de negocio sin excepción

- **WHEN** una operación retorna denegación, conflicto o error de validación mediante una respuesta normal
- **THEN** la auditoría registra el resultado de rechazo o error aplicable y evita clasificarlo como éxito

#### Scenario: Consulta pública sin emisión

- **WHEN** el portal devuelve una respuesta neutral de RF-27
- **THEN** la auditoría registra el resultado «sin emisión verificable» con correlación y actor interno o contexto anónimo, omitiendo el código ingresado y los datos registrales

#### Scenario: Escritura de auditoría no disponible

- **WHEN** falla la escritura de auditoría durante una denegación o tras resolver una operación
- **THEN** el fallo queda observable con correlación y datos mínimos, la decisión de acceso se mantiene y el registro de fallo no convierte un rechazo ni una escritura no confirmada en éxito

#### Scenario: Consultar y preservar la bitácora

- **WHEN** un usuario autorizado consulta por fecha, actor, acción, entidad o resultado, o se intenta modificar o eliminar un evento desde la aplicación
- **THEN** las consultas autorizadas usan filtros y paginación en servidor, orden estable y campos seguros, y la modificación o eliminación se impide
- **AND** se auditan las consultas y denegaciones, sin exponer credenciales, OTP, tokens, códigos privados ni datos personales innecesarios

#### Scenario: Auditoría obligatoria de cambios municipales

- **WHEN** se modifica una cuenta municipal, su habilitación, roles o capacidades
- **THEN** el cambio y su auditoría se confirman en una transacción compartida de la base única, y una falla al escribir la bitácora impide completar el cambio
- **AND** el registro conserva una referencia segura a la cuenta y al actor sin incluir datos innecesarios

### Requirement: Persistir pagos idempotentes

El sistema SHALL conservar órdenes y estados de pago asociados al expediente y SHALL evitar efectos duplicados al reutilizar una clave de idempotencia. SHALL garantizar por SQL una sola orden sin anular y un solo cobro por expediente, conservando las referencias únicas, el importe histórico y la evidencia de intentos y órdenes anuladas (RF-04/32, RN-24/25/26).

#### Scenario: Reintentar creación de pago

- **WHEN** se repite una solicitud con la misma clave de idempotencia
- **THEN** el sistema devuelve o reutiliza el resultado previamente asociado sin crear otra operación financiera

#### Scenario: Confirmación ambigua

- **WHEN** SAT no responde o devuelve un estado no reconocido
- **THEN** el expediente no avanza a revisión y el pago queda pendiente de consulta controlada

#### Scenario: Confirmación concurrente de caja

- **WHEN** dos operaciones autorizadas compiten por registrar el pago de un expediente
- **THEN** solo una se confirma de forma consistente con su orden y con el hecho de trámite correspondiente
- **AND** un fallo parcial no deja el expediente con plazo sin el pago ordinario confirmado ni el pago ordinario sin su efecto de trámite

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
