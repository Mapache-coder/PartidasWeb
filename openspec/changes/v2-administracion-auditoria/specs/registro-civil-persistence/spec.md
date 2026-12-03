# Registrar auditoría de operaciones

## MODIFIED Requirements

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
