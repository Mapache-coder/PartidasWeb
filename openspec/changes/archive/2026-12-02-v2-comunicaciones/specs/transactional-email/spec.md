# Correo operativo de trámites

## ADDED Requirements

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
