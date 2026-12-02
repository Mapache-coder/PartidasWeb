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

### Requirement: Persistir pagos idempotentes

El sistema SHALL conservar órdenes y estados de pago asociados al expediente y SHALL evitar efectos duplicados cuando se reutilice una clave de idempotencia.

#### Scenario: Reintentar creación de pago

- **WHEN** se repite una solicitud con la misma clave de idempotencia
- **THEN** el sistema devuelve o reutiliza el resultado previamente asociado sin crear otra operación financiera

#### Scenario: Confirmación ambigua

- **WHEN** SAT no responde o devuelve un estado no reconocido
- **THEN** el expediente no avanza a revisión y el pago queda pendiente de consulta controlada
