# integration-options Specification

## Purpose

Centraliza la configuración operativa de OCR, pagos SAT y firma digital para que las integraciones sean configurables por entorno, validables al iniciar y seguras frente a secretos ausentes o inválidos.

## Requirements

### Requirement: Validar opciones de integración al iniciar

El sistema SHALL cargar y validar `OcrSettings`, `SatPaymentSettings` y `DigitalSignatureSettings` antes de atender solicitudes protegidas.

#### Scenario: Configuración válida

- **WHEN** todos los bloques requeridos contienen endpoints permitidos, timeouts positivos e identificadores no vacíos
- **THEN** la aplicación inicia y registra las opciones tipadas sin exponer secretos

#### Scenario: Configuración inválida

- **WHEN** falta una opción requerida o un timeout no es positivo
- **THEN** la aplicación falla explícitamente durante el arranque con un mensaje operativo sin revelar valores sensibles

### Requirement: Mantener secretos fuera del código fuente

El sistema SHALL obtener API keys, certificados y credenciales desde configuración segura por entorno y SHALL rechazar valores de desarrollo inseguros en entornos no locales.

#### Scenario: Secreto provisto externamente

- **WHEN** una clave se suministra mediante un proveedor seguro de configuración
- **THEN** el servicio puede resolver la opción sin persistir ni mostrar la clave en logs

#### Scenario: Secreto de ejemplo en producción

- **WHEN** un entorno no local contiene una clave marcada como dummy o ausente
- **THEN** el arranque se detiene y solicita configuración segura

### Requirement: Aplicar opciones a integraciones

El sistema SHALL usar las opciones validadas para seleccionar endpoint, timeout, identificador de comercio, entidad firmante y correlación de solicitudes.

#### Scenario: Solicitud OCR

- **WHEN** el operador inicia OCR para un documento válido
- **THEN** la integración usa el endpoint y timeout configurados y envía la correlación del expediente

#### Scenario: Solicitud SAT

- **WHEN** el ciudadano crea o consulta un pago
- **THEN** la integración usa la configuración SAT vigente y conserva la clave de idempotencia

#### Scenario: Firma digital

- **WHEN** el registrador solicita firma
- **THEN** el servicio usa la entidad y endpoint configurados y no permite entregar el documento si la respuesta no es válida
