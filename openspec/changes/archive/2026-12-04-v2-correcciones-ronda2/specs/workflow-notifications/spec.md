## MODIFIED Requirements

### Requirement: Consultar y marcar avisos propios

La bandeja SHALL mostrar avisos leídos y no leídos únicamente al destinatario autorizado. La marca de lectura SHALL ser idempotente, validar antifalsificación y no habilitar acceso al recurso enlazado (RF-15, PER-18).

#### Scenario: Lectura autorizada

- **WHEN** el destinatario abre su bandeja y confirma la lectura de un aviso propio
- **THEN** la bandeja refleja la lectura persistida y el reintento conserva el mismo resultado

#### Scenario: Acceso ajeno o sesión insuficiente

- **WHEN** se intenta consultar, marcar o seguir un enlace sin sesión o autorización suficiente
- **THEN** se aplican las guardas correspondientes sin revelar el aviso o el recurso a cuentas ajenas

#### Scenario: Revocación o reasignación institucional

- **WHEN** se consulta la bandeja, el contador, el detalle directo o se marca una alerta institucional tras perder la habilitación, capacidad o asignación correspondiente
- **THEN** se oculta la alerta y se deniega el marcado sin modificar el registro histórico de auditoría
- **AND** el ciudadano conserva el acceso a los avisos de sus propias solicitudes

#### Scenario: Consultar un aviso generado por un hecho confirmado

- **WHEN** el portal confirma un hecho que genera un aviso ciudadano y su propietario abre la bandeja con sesión completa
- **THEN** el aviso persistido aparece una sola vez en los filtros aplicables y en el contador cuando esté sin leer, con la misma propiedad en detalle y marcado
- **AND** esa consulta no renueva la sesión y la entrega de correo no condiciona el acceso ni crea avisos duplicados
- **AND** se conservan las notificaciones municipales y sus alertas de 24, 36 y 48 horas con las reglas vigentes de acceso y destinatario
