# transactional-email Specification

## Purpose

Entrega mensajes de confirmación, segundo paso y recuperación mediante un adaptador intercambiable y una configuración autorizada por entorno.

## Requirements

### Requirement: Entregar mensajes de identidad por un proveedor habilitado

El sistema SHALL cursar confirmación, OTP y recuperación mediante un proveedor intercambiable seleccionado en servidor. Usará Mailpit local y un proveedor autorizado para Azure cuando se configure. La entrega SHALL conservar la correlación y omitir secretos de logs y auditoría (RF-34, RN-41, SEG-19, RNF-12, DEC-12, PD-08).

#### Scenario: Correo local de prueba

- **WHEN** se genera un mensaje de identidad con el perfil local
- **THEN** Mailpit captura el mensaje y la aplicación registra solo propósito, resultado y correlación

#### Scenario: Correo autorizado en Azure

- **WHEN** se habilita el perfil de demostración Azure
- **THEN** solo se usa el proveedor autorizado con configuración segura

#### Scenario: Entrega indisponible o timeout

- **WHEN** el proveedor rechaza el envío o su resultado es incierto
- **THEN** el estado de confirmación, sesión y contraseña no avanza por ese fallo y el reenvío queda sujeto a sus controles

#### Scenario: Reintento y minimización

- **WHEN** se reintenta una entrega elegible
- **THEN** se respeta el intervalo persistido de al menos 60 segundos y la vigencia del artefacto, y ningún código, token o enlace completo aparece en diagnóstico o auditoría

#### Scenario: Respuesta pública independiente de SMTP

- **WHEN** se solicita públicamente recuperar la contraseña o reenviar confirmación para un correo válido, elegible o no
- **THEN** el servidor responde con el mismo contenido y estado HTTP sin esperar a que el trabajador evalúe la cuenta o el proveedor acepte el envío

#### Scenario: Resultado del transporte correlacionado

- **WHEN** un envío es aceptado, rechazado o tiene entrega incierta
- **THEN** M06 distingue el resultado y comparte correlación con M01, sin registrar credenciales SMTP, destinatarios, contraseñas, códigos, tokens ni enlaces

### Requirement: Despachar avisos operativos mediante el transporte configurado

M06 SHALL usar el transporte autorizado y Mailpit local para los avisos operativos habilitados. SHALL persistir trabajos y reintentos limitados, distinguir el resultado efectivo y mantener las transiciones de negocio independientes del SMTP (RF-15/34, RN-41, CT-21, PD-08).

#### Scenario: Aviso de negocio con SMTP indisponible

- **WHEN** un aviso operativo habilitado para correo encuentra el transporte indisponible
- **THEN** el trámite y su aviso interno quedan disponibles y el trabajo de correo se conserva por un máximo de tres intentos, incluido el inicial, con esperas de uno y cinco minutos

#### Scenario: Reinicio durante un despacho

- **WHEN** el proceso se reinicia con trabajos sin confirmar
- **THEN** recupera los pendientes de forma coordinada en SQL sin duplicar trabajos y registra como incierto un intento cuya reserva venció sin resultado

#### Scenario: Aceptación, fallo o incertidumbre del transporte

- **WHEN** el transporte acepta, rechaza o devuelve resultado incierto para un aviso operativo
- **THEN** se registra el resultado correlacionado, se reintentan solo los fallos elegibles dentro de sus límites y nunca se presenta la aceptación SMTP como entrega confirmada al buzón
- **AND** un reintento tras incertidumbre conserva la identidad del trabajo y su correlación, aun cuando SMTP pueda entregar una copia adicional
- **AND** al agotar el límite se registra un fallo o incertidumbre definitivos sin revertir operaciones confirmadas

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
