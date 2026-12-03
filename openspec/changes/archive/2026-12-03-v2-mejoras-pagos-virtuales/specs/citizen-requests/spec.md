## MODIFIED Requirements

### Requirement: Restringir el seguimiento de solicitudes a su propietario

El seguimiento ciudadano SHALL aplicar sesión completa y control de propiedad en listado, detalle y accesos directos, incluidos expedientes solicitados para terceros (PD-01/05, RF-11/33, RN-16/17).

#### Scenario: Seguimiento propio

- **WHEN** un ciudadano con sesión completa consulta sus solicitudes
- **THEN** obtiene solo los expedientes en los que consta como solicitante con estado, historial y plazo disponibles

#### Scenario: Sesión incompleta o expediente ajeno

- **WHEN** una sesión incompleta o revocada intenta consultar expedientes o el ciudadano accede directamente a un expediente ajeno
- **THEN** el servidor deniega el acceso sin exponer información del expediente

#### Scenario: Titulares visibles con autorización vigente

- **WHEN** el solicitante autorizado abre un trámite propio con autorización vigente para consultar los titulares
- **THEN** el seguimiento muestra los nombres históricos completos permitidos e identifica al solicitante por separado
- **AND** si la autorización sobre los titulares no está vigente, el trámite continúa visible para su propietario sin esos datos

#### Scenario: Mostrar activas, recientes y archivadas

- **WHEN** el solicitante consulta sus trámites en un instante UTC determinado
- **THEN** la vista distingue las activas y recientes de las cerradas sin pago hace al menos 24 horas y las entregadas hace al menos 90 días
- **AND** los umbrales se calculan desde los hechos de cierre definitivo y publicación durable y se conservan historial, avisos y descargas autorizadas en todos los grupos

#### Scenario: Expediente sin fecha fiable u obligación financiera pendiente

- **WHEN** falta evidencia fiable de cierre o publicación en un expediente heredado, o siguen pendientes cupos u obligaciones financieras
- **THEN** el expediente permanece en una vista vigente sin inferir fechas de cierre a partir de la migración o de cambios posteriores
- **AND** una conciliación tardía puede devolver la visibilidad vigente sin reabrir el estado terminal ni recrear cupos

#### Scenario: Cupos, titulares y plazos del propietario

- **WHEN** el ciudadano con sesión completa consulta su seguimiento
- **THEN** se muestran los cupos disponibles a partir de las ocupaciones persistidas, el estado y los nombres autorizados, incluidos ambos contrayentes cuando corresponda
- **AND** se distingue la reserva para pago del tiempo restante del plazo original de 48 horas desde el pago confirmado, con persistencia UTC y presentación en horario peruano

#### Scenario: Consultas automáticas del estado de pago

- **WHEN** el navegador consulta automáticamente el estado del pago virtual
- **THEN** se valida sesión completa y propiedad en cada consulta y se devuelve solo el estado persistido autorizado
- **AND** la consulta no registra actividad ni amplía ni renueva la vigencia de la sesión y cesa al perder autorización

### Requirement: Validar transiciones y definir el contrato de pago confirmado

M03 SHALL aceptar solo hechos autorizados con revisión vigente. M04 SHALL acreditar el hecho de pago simulado. El contrato SHALL correlacionar expediente, orden, importe, moneda y confirmación verificable. SHALL fijar 48 horas consecutivas desde la confirmación válida una sola vez, sin ejecutar pagos (PD-03, RF-04/23/32, RN-06/08/24 a RN-26).

#### Scenario: Estado arbitrario o revisión obsoleta

- **WHEN** el navegador intenta imponer un estado o se recibe una transición con revisión obsoleta
- **THEN** el servidor rechaza el cambio sin alterar el estado, cupo ni plazo

#### Scenario: Asociación de orden protegida ante incertidumbre o pago

- **WHEN** se pide una cotización para crear una orden o se intenta asociar una referencia nueva, incluso en carrera con un hecho de incertidumbre
- **THEN** solo se admite sobre una reserva vigente sin orden, sin pago incierto ni conciliación excepcional y, para la asociación, con revisión vigente comprobada bajo el mismo bloqueo SQL
- **AND** un intento rechazado conserva orden, evidencia y cupo, y el reintento idéntico de la asociación devuelve su resultado original sin sustituir una orden pagada

#### Scenario: Desvincular una orden definitivamente anulada

- **WHEN** M04 acredita bajo la transacción compartida que la orden vinculada no fue pagada y se anula definitivamente con la reserva vigente
- **THEN** M03 permite asociar una nueva orden sin modificar el vencimiento de la reserva y M04 conserva el historial de la anterior

#### Scenario: Confirmación válida y repetición

- **WHEN** M04 acredita una confirmación dentro del flujo ordinario de una reserva vigente para una orden asociada, con importe y moneda válidos y expediente en SOL-PENDIENTE-PAGO
- **THEN** M03 pasa a SOL-PAGADA y fijar el vencimiento a 48 horas consecutivas desde el instante UTC confirmado
- **AND** una confirmación repetida, una subsanación o un vencimiento posterior conservan los instantes originales

#### Scenario: Confirmación no acreditada o tardía

- **WHEN** el pago permanece pendiente, fallido o incierto, la evidencia es inválida o se acredita una confirmación tardía incluso tras el cierre
- **THEN** no se habilita atención ni se inicia el plazo
- **AND** la evidencia auténtica tardía se conserva para conciliación excepcional sin reapertura ni reapropiación automática de un cupo

#### Scenario: Carrera entre confirmación y cierre

- **WHEN** el cierre de una reserva compite en SQL con una confirmación de pago
- **THEN** se reevalúan el estado y la evidencia dentro de la transacción sin confirmar simultáneamente el pago ordinario y el cierre sin pago
- **AND** el cierre ya confirmado deriva la confirmación posterior a conciliación excepcional y conserva su evidencia

#### Scenario: Conservación de evidencia de orden histórica

- **WHEN** M04 acredita bajo la transacción compartida un cobro tardío de una orden histórica
- **THEN** M03 conserva el hecho por referencia y marca la conciliación excepcional sin sustituir la orden vigente ni cambiar estado, cupo o plazo

#### Scenario: Acreditación de un nuevo pago virtual

- **WHEN** M04 entrega evidencia acreditada del SAT simulado para un pago virtual ordinario
- **THEN** M03 aplica las mismas guardas de orden, reserva de 15 minutos, una copia, máximo de tres solicitudes activas, estado y cupo
- **AND** conserva la atomicidad del hecho y el plazo único de 48 horas desde la acreditación válida, y mantiene la compatibilidad con órdenes históricas
