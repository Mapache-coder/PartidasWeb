# Spec Delta

## Purpose

Implementa la persistencia transaccional y auditable del Registro Civil para expedientes, actas, pagos y registros de auditoría, con prevención de duplicados y migración inicial verificable.

## ADDED Requirements

### Requirement: Persistir entidades del Registro Civil

El sistema SHALL persistir expedientes, actas registrales, pagos SAT y eventos de auditoría con identificadores estables, relaciones válidas, estados controlados y fechas UTC.

#### Scenario: Crear expediente y acta relacionada

- **WHEN** se guarda un expediente con un acta registral válida
- **THEN** ambas entidades se persisten con sus claves y la relación hacia el expediente existente

#### Scenario: Rechazar relación inexistente

- **WHEN** se intenta guardar un acta o pago con un `ExpedienteId` inexistente
- **THEN** la operación falla con un error explícito y no deja registros huérfanos

### Requirement: Impedir duplicidad registral exacta

El sistema SHALL impedir dos actas con la misma combinación `(TipoActa, NumeroActa, Anio)` mediante una restricción de unicidad persistida.

#### Scenario: Primer registro registral

- **WHEN** se guarda una acta cuya combinación registral no existe
- **THEN** la operación se completa y la combinación queda protegida por el índice único

#### Scenario: Segundo registro registral

- **WHEN** se intenta guardar otra acta con la misma combinación registral
- **THEN** la persistencia rechaza la operación, traduce el conflicto a un resultado de duplicidad y no confirma cambios parciales

### Requirement: Detectar coincidencias de titulares

El sistema SHALL comparar titulares y DNI normalizados para señalar coincidencias potenciales antes de confirmar un acta, sin reemplazar el bloqueo de duplicidad exacta.

#### Scenario: Coincidencia potencial

- **WHEN** una acta tiene titulares o DNI coincidentes con otro registro y una identidad registral diferente
- **THEN** el servicio devuelve una alerta de revisión y no marca el acta como validada automáticamente

#### Scenario: Sin coincidencias

- **WHEN** los titulares y DNI no coinciden con registros existentes
- **THEN** el servicio permite continuar la revisión sin generar una alerta potencial

### Requirement: Aplicar transacciones y concurrencia

El sistema SHALL guardar los cambios de expediente, acta y auditoría dentro de una unidad transaccional y SHALL rechazar actualizaciones basadas en una versión obsoleta.

#### Scenario: Fallo durante la operación

- **WHEN** falla la persistencia de una parte de la operación transaccional
- **THEN** se revierten los cambios de expediente, acta y auditoría asociados

#### Scenario: Conflicto de concurrencia

- **WHEN** dos operaciones actualizan la misma versión de un acta
- **THEN** la segunda operación recibe un conflicto explícito y no sobrescribe la versión confirmada

### Requirement: Persistir pagos de forma idempotente

El sistema SHALL guardar órdenes y estados de pago asociados al expediente y SHALL reutilizar el resultado cuando se repita la misma clave de idempotencia.

#### Scenario: Primera solicitud de pago

- **WHEN** se registra una orden con una clave de idempotencia nueva
- **THEN** se persiste un único pago asociado al expediente y su estado inicial

#### Scenario: Reintento de solicitud de pago

- **WHEN** se repite la solicitud con la misma clave de idempotencia
- **THEN** se devuelve el pago existente sin crear una segunda orden local

### Requirement: Auditar éxitos y fallos

El sistema SHALL registrar operaciones de persistencia, cambios de estado, duplicidades, conflictos y pagos con actor, correlación, recurso, fecha UTC y resultado, sin secretos ni payloads innecesarios.

#### Scenario: Operación exitosa

- **WHEN** una operación de persistencia termina correctamente
- **THEN** se crea un evento de auditoría con resultado exitoso y su correlación

#### Scenario: Operación rechazada

- **WHEN** una operación falla por validación, duplicidad, concurrencia o relación inválida
- **THEN** se crea un evento de auditoría con resultado de error y código seguro

### Requirement: Crear migración inicial reproducible

El sistema SHALL proporcionar una migración inicial que cree el esquema requerido, sus relaciones y el índice único registral sin ejecutar migraciones destructivas automáticamente al iniciar la aplicación.

#### Scenario: Generar y revisar migración

- **WHEN** se genera la migración desde el modelo actual
- **THEN** el SQL resultante contiene las cuatro tablas, claves, restricciones e índice único esperado

#### Scenario: Arranque sin migración automática destructiva

- **WHEN** la aplicación inicia en un entorno con una base existente
- **THEN** no elimina ni modifica datos automáticamente por ejecutar migraciones implícitas
