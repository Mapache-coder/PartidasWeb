# Spec Delta

## ADDED Requirements

### Requirement: Mostrar un contador privado de avisos y su bandeja accesible

La campana SHALL mostrar el número real de avisos no leídos autorizados en la sesión y ofrecer acceso a una bandeja adaptable con filtros y marcado de lectura (RF-15, RF-30).

#### Scenario: Bandeja, filtros y lectura confirmada

- **WHEN** el destinatario autorizado consulta su campana o cambia el estado a leído
- **THEN** el contador refleja sus avisos no leídos vigentes, incluido cero, y la bandeja permite distinguir todos, leídos y no leídos
- **AND** el contador se actualiza tras una lectura confirmada o una nueva consulta permitida y ofrece un nombre accesible

#### Scenario: Pérdida de autorización o consulta automática

- **WHEN** el aviso es ajeno o cambian la asignación, capacidad o vigencia de sesión aplicable
- **THEN** contador, listado, detalle y marcado excluyen o rechazan ese aviso según las reglas autorizadas y preservan el historial
- **AND** las consultas automáticas que se usen no prolongan las sesiones ni muestran datos de avisos fuera del ámbito permitido
