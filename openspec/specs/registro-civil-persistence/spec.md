# registro-civil-persistence Specification

## Purpose

Proporciona persistencia transaccional y auditable para expedientes, actas registrales y pagos del Registro Civil, manteniendo integridad, trazabilidad y prevención de duplicados.

## Requirements

### Requirement: Persistir expedientes y actas registrales

El sistema SHALL guardar expedientes y actas con identificadores estables, tipo de acta, estado, titulares, fechas y referencias al documento fuente.

#### Scenario: Crear expediente

- **WHEN** un ciudadano inicia una solicitud válida
- **THEN** el sistema crea un expediente único en estado Borrador o Pendiente de Pago y conserva la fecha UTC de creación

#### Scenario: Asociar acta a expediente

- **WHEN** un operador registra o valida un acta
- **THEN** el acta queda vinculada a un expediente existente y la operación rechaza referencias inexistentes

### Requirement: Prevenir duplicidad de actas

El sistema SHALL impedir duplicados exactos mediante la identidad compuesta `(TipoActa, NumeroActa, Anio)` y SHALL alertar coincidencias de titulares o DNI antes de confirmar.

#### Scenario: Duplicado exacto

- **WHEN** se intenta confirmar una acta con la misma identidad compuesta de un registro existente
- **THEN** la persistencia rechaza la operación y el expediente conserva un error de duplicidad auditable

#### Scenario: Coincidencia potencial

- **WHEN** titulares o DNI normalizados coinciden con otro registro aunque la identidad compuesta sea diferente
- **THEN** el sistema muestra una alerta para revisión del operador sin bloquear automáticamente el registro

### Requirement: Mantener transiciones y concurrencia

El sistema SHALL aceptar únicamente transiciones de estado definidas y SHALL evitar que revisiones concurrentes sobrescriban cambios confirmados.

#### Scenario: Transición inválida

- **WHEN** una solicitud intenta saltar a un estado no permitido
- **THEN** el sistema rechaza la transición y registra el motivo sin cambiar el estado anterior

#### Scenario: Conflicto de revisión

- **WHEN** dos operadores guardan cambios sobre la misma versión de un acta
- **THEN** el segundo guardado recibe un conflicto y debe recargar la versión vigente antes de continuar

### Requirement: Registrar auditoría de operaciones

El sistema SHALL registrar autenticaciones, cambios de estado, accesos a actas, integraciones y decisiones con actor, correlación, recurso, fecha UTC y resultado.

#### Scenario: Operación exitosa auditada

- **WHEN** una operación protegida concluye correctamente
- **THEN** se crea un evento de auditoría con resultado exitoso y sin secretos ni payloads innecesarios

#### Scenario: Operación fallida auditada

- **WHEN** una operación es rechazada por validación, autorización o integración
- **THEN** se registra el código y resultado del fallo y se conserva el estado seguro del expediente

### Requirement: Persistir pagos idempotentes

El sistema SHALL conservar órdenes y estados de pago asociados al expediente y SHALL evitar efectos duplicados cuando se reutilice una clave de idempotencia.

#### Scenario: Reintentar creación de pago

- **WHEN** se repite una solicitud con la misma clave de idempotencia
- **THEN** el sistema devuelve o reutiliza el resultado previamente asociado sin crear otra operación financiera

#### Scenario: Confirmación ambigua

- **WHEN** SAT no responde o devuelve un estado no reconocido
- **THEN** el expediente no avanza a revisión y el pago queda pendiente de consulta controlada
