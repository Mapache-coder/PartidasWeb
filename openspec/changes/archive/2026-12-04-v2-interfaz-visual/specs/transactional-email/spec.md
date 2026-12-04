# Spec Delta

## ADDED Requirements

### Requirement: Presentar correos transaccionales accesibles e institucionales

Los correos vigentes SHALL ofrecer presentación institucional legible en HTML y equivalente en texto plano, conservar sus destinatarios autorizados y usar las rutas seguras existentes (RF-15, RF-30, PD-05, PD-08).

#### Scenario: Recepción con o sin HTML e imágenes

- **WHEN** el destinatario abre un correo de identidad o de trámite con HTML, imágenes bloqueadas o solo texto
- **THEN** conserva un asunto y mensaje comprensibles, con acciones de enlace descriptivas, texto alternativo pertinente y distinción de la simulación cuando aplica
- **AND** los enlaces al portal se construyen con la configuración y comprobaciones vigentes, sin incluir DNI, adjuntar partidas ni añadir datos innecesarios, y los OTP y enlaces de identidad se limitan a sus mensajes autorizados

#### Scenario: Código de acceso legible

- **WHEN** el destinatario recibe un OTP de acceso
- **THEN** la versión HTML resalta el código, y ambas alternativas indican su vigencia vigente y que debe mantenerse privado

#### Scenario: Fallo de transporte o reintento

- **WHEN** Mailpit o el transporte configurado recibe el mensaje, falla un intento o el resultado es incierto
- **THEN** se preservan las políticas vigentes de destinatarios, reintentos, auditoría, privacidad y vigencia de credenciales temporales
