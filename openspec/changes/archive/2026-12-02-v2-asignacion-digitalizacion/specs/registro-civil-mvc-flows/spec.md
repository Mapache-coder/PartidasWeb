# Delta de registro-civil-mvc-flows

## MODIFIED Requirements

### Requirement: Gestionar flujo del operador

La aplicación SHALL limitar la bandeja, revisión, duplicidad, observación y decisiones del trabajador a expedientes pagados con asignación vigente para ese trabajador y sus etapas autorizadas (RF-12, RN-16). La revisión OCR corresponde a la capacidad diferida RF-16.

#### Scenario: Seleccionar perfil institucional

- **WHEN** una persona selecciona Personal Municipal en el login
- **THEN** ve campos de usuario institucional, contraseña y un aviso de acceso restringido a personal autorizado

#### Scenario: Validar expediente pagado

- **WHEN** el trabajador autorizado abre un expediente en revisión con asignación vigente y pago confirmado
- **THEN** accede a documentos, coincidencias y acciones habilitadas según su asignación y etapa

#### Scenario: Revisar OCR

- **WHEN** RF-16 se habilita mediante un cambio posterior y existe un resultado pendiente para una asignación autorizada
- **THEN** el trabajador puede revisar campos, confianza y fuente antes de confirmar datos registrales

#### Scenario: Solicitar subsanación

- **WHEN** el trabajador autorizado, asignado al expediente y en la etapa vigente, detecta una inconsistencia corregible
- **THEN** puede registrar la observación mediante el flujo de subsanación habilitado, con plazo, cambio de estado y aviso según la capacidad aplicable

#### Scenario: Recuperar PDF de un expediente asignado

- **WHEN** el trabajador solicita un PDF privado mediante una acción MVC directa
- **THEN** el servidor comprueba permiso, asignación vigente y versión vinculada al expediente antes de recuperar el archivo
