# workflow-notifications Specification

## Purpose
Entregar avisos y alertas persistentes de trámites mediante una bandeja privada, con plazos verificables, recuperación y auditoría.

## Requirements

### Requirement: Persistir avisos desde hechos de negocio confirmados

M06 SHALL persistir un aviso interno por solicitud registrada, pago confirmado ordinario, publicación durable y devolución autorizada, denegada o completada. SHALL deduplicarlo por hecho, destinatario y canal y recuperar el trabajo pendiente tras reinicios (RF-15/34, RN-41, CT-20).

#### Scenario: Aviso de transición confirmada

- **WHEN** se confirma una de las seis transiciones cubiertas
- **THEN** se persiste el aviso interno para el destinatario autorizado dentro de la transacción que registra el hecho
- **AND** pago confirmado, documento disponible y devolución autorizada o completada generan además un trabajo de correo
- **AND** los cobros distintos de un mismo expediente pueden tener avisos de devolución independientes y una repetición del mismo hecho no duplica el aviso

#### Scenario: Operación inconclusa o revertida

- **WHEN** se revierte la transacción, el cobro está incierto o en conciliación tardía, o el documento todavía no queda publicado
- **THEN** no aparece un aviso que anuncie como confirmado ese hecho de negocio

#### Scenario: Reintento concurrente tras reinicio

- **WHEN** se reinicia el servicio o varios ejecutores recuperan el mismo hecho pendiente
- **THEN** se procesa con la clave persistida y se conserva un único aviso por destinatario y canal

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

### Requirement: Alertar y escalar usando el plazo original

El sistema SHALL crear alertas internas a las 24 y 36 horas y escalar al vencer las 48 horas desde el pago confirmado ordinario, con destinatarios autorizados. SHALL excluir expedientes definitivamente cerrados, conservar el plazo original y deduplicar cada hito (PD-03, RF-15/23, RN-08/31).

#### Scenario: Hito de un expediente activo

- **WHEN** un expediente elegible alcanza 24 o 36 horas o vence su plazo original de 48 horas
- **THEN** se registra una alerta o escalamiento por hito y destinatario sin alterar el plazo, estado ni cupo del trámite
- **AND** a las 24 horas se avisa al responsable vigente y a las 36 y 48 se incluye al supervisor autorizado. Si falta responsable vigente, se avisa al supervisor

#### Scenario: Recuperación de hitos tras interrupción

- **WHEN** se retoma la revisión de pendientes que se ejecuta cada 60 segundos
- **THEN** se recuperan únicamente hitos de expedientes que siguen elegibles sin reiniciar el plazo ni duplicar avisos

#### Scenario: Escalamiento pendiente y cambio de responsable

- **WHEN** aparece un supervisor autorizado después de avisar al responsable, o cambia el responsable de un expediente elegible
- **THEN** se entrega cada obligación pendiente por hito, ámbito y destinatario aunque ya exista otro aviso del mismo hito
- **AND** la unicidad SQL evita repetir entregas de esa obligación y el cierre impide registrar obligaciones nuevas

#### Scenario: Cierre concurrente o previo

- **WHEN** se evalúa un hito con un expediente cerrado o su cierre compite con la generación de avisos
- **THEN** se comprueba el estado vigente bajo las guardas de transición y se omiten alertas nuevas tras el cierre
- **AND** el historial de alertas ya emitidas permanece disponible para auditoría

### Requirement: Minimizar contenido y auditar resultados de comunicación

M06 SHALL usar contenido mínimo sin PDF, adjuntos registrales, DNI, tokens o datos personales innecesarios. SHALL auditar creación, denegaciones, lecturas y resultados del despacho con actor permitido, referencia segura, instante UTC y correlación (RF-13/15, RN-40/41).

#### Scenario: Resultado efectivo y privacidad

- **WHEN** se registra, consulta o despacha un aviso, o el transporte falla o queda incierto
- **THEN** la auditoría distingue el resultado efectivo y omite destinatarios de correo, cuerpo, credenciales y enlaces sensibles
- **AND** el aviso conserva el acceso autorizado y no expone documentos ni secretos

### Requirement: Comunicar la imposibilidad definitiva de emisión al propietario

M06 SHALL persistir una notificación interna privada y un trabajo de correo por decisión administrativa definitiva confirmada. SHALL deduplicar por hecho, destinatario y canal y reutilizar recuperación, minimización y auditoría existentes (RF-13/15/34, RN-41).

#### Scenario: Aviso con motivo comprensible

- **WHEN** M03 confirma una imposibilidad definitiva de emisión
- **THEN** el propietario recibe un aviso privado y un correo con un motivo comprensible y el estado que corresponda. Ambos omiten evidencia privada, documentos, DNI y secretos
- **AND** la comunicación se vincula al hecho definitivo y es independiente del resultado posterior de una eventual devolución

#### Scenario: Reintento SMTP y ausencia de decisión

- **WHEN** un envío falla, se reanuda el despacho o se repite la misma decisión
- **THEN** se conserva un único aviso interno y un trabajo de correo recuperable. El resultado de SMTP no altera la decisión, el plazo ni el cupo
- **AND** una subsanación, transacción revertida o evaluación pendiente no produce aviso definitivo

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

### Requirement: Avisar de nuevas tareas institucionales

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-016).

#### Scenario: Contador autorizado de bandejas

- **WHEN** un perfil municipal visualiza o revisa una bandeja autorizada
- **THEN** la navegación MUST informar tareas vigentes y resaltar novedades hasta revisar la bandeja sin extender la sesión ni exponer tareas ajenas; debe respetar el movimiento reducido
- **AND** el menú muestra el número de pendientes en un círculo, con énfasis dorado para novedades y una descripción accesible sin etiqueta visual adicional
