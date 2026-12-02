# integration-options Specification

## Purpose

Centraliza la configuración operativa de OCR, pagos SAT y firma digital para que las integraciones sean configurables por entorno, validables al iniciar y seguras frente a secretos ausentes o inválidos.

## Requirements

### Requirement: Validar opciones de integración al iniciar

El sistema SHALL validar la configuración de los proveedores habilitados antes de atender solicitudes protegidas, incluido el correo requerido por el modo de identidad.

#### Scenario: Configuración válida

- **WHEN** todos los proveedores habilitados tienen configuración válida y el correo requerido tiene un perfil apropiado
- **THEN** la aplicación inicia y registra las opciones tipadas sin exponer secretos

#### Scenario: Configuración inválida

- **WHEN** falta una opción requerida de un proveedor habilitado o falla su validación
- **THEN** la aplicación falla explícitamente durante el arranque con un mensaje operativo sin revelar valores sensibles

#### Scenario: Integraciones heredadas deshabilitadas

- **WHEN** el correo está configurado y OCR, SAT externo o firma oficial están deshabilitados
- **THEN** identidad puede iniciar con el perfil autorizado sin exigir las opciones de esas integraciones

### Requirement: Mantener secretos fuera del código fuente

El sistema SHALL obtener API keys, certificados y credenciales desde configuración segura por entorno y SHALL rechazar valores de desarrollo inseguros en entornos no locales.

#### Scenario: Secreto provisto externamente

- **WHEN** una clave se suministra mediante un proveedor seguro de configuración
- **THEN** el servicio puede resolver la opción sin persistir ni mostrar la clave en logs

#### Scenario: Secreto de ejemplo en producción

- **WHEN** un proveedor habilitado en un entorno no local tiene una clave ausente o marcada como dummy
- **THEN** el arranque se detiene y solicita configuración segura

### Requirement: Aplicar opciones a integraciones

El sistema SHALL utilizar opciones validadas para los proveedores habilitados y conservar la correlación aplicable. La selección de perfiles seguirá el alcance aprobado de cada capacidad.

#### Scenario: Solicitud OCR

- **WHEN** se habilita RF-16 en un cambio posterior y el operador inicia OCR para un documento válido
- **THEN** la integración usa el endpoint y timeout configurados y envía la correlación del expediente

#### Scenario: Solicitud SAT

- **WHEN** la capacidad financiera se habilita y el ciudadano crea o consulta un pago simulado
- **THEN** la integración usa el perfil SAT simulado aprobado y conserva la clave de idempotencia

#### Scenario: Firma digital

- **WHEN** se habilita una integración de firma oficial mediante una autorización posterior y el registrador solicita firma
- **THEN** el servicio usa las opciones habilitadas y bloquea la entrega ante una respuesta inválida; el modo de demostración permanece simulado

#### Scenario: Selección del transporte de identidad

- **WHEN** M06 solicita el proveedor de correo configurado para el entorno
- **THEN** se usa el perfil validado y una configuración inválida no concede acceso ni activa un proveedor alternativo por inferencia
