# Cancelación y seguimiento ciudadano

## MODIFIED Requirements

### Requirement: Reservar y liberar cupos de forma atómica

M03 SHALL limitar a tres los cupos activos totales por ciudadano mediante restricciones SQL, reservando por 15 minutos con retención ante incertidumbre. SHALL impedir en SQL dos solicitudes activas del mismo ciudadano sobre la misma acta y liberar de forma idempotente al cierre definitivo sin pago, publicación durable o devolución cobrada (PD-02, RN-04/14/27).

#### Scenario: Cuarto cupo y altas concurrentes

- **WHEN** se confirma un alta con tres cupos ocupados o dos altas diferentes compiten por el último cupo
- **THEN** se rechazan las altas que excederían el límite
- **AND** cada rechazo deja el estado persistido sin expediente ni reserva parcial

#### Scenario: Duplicidad activa y nueva solicitud después del cierre

- **WHEN** el mismo ciudadano usa claves distintas para solicitar la misma acta, incluso en operaciones concurrentes
- **THEN** solo una solicitud puede quedar activa y las demás reciben un conflicto de negocio
- **AND** después del cierre definitivo puede registrar otra solicitud con una clave nueva si tiene cupo
- **AND** un reintento con la clave y los datos originales devuelve el expediente anterior sin reactivarlo

#### Scenario: Cierre definitivo sin pago

- **WHEN** el proceso automático revisa una reserva vencida con evidencia suficiente de ausencia definitiva de pago
- **THEN** la transición a SOL-CERRADA-SIN-PAGO y la liberación ocurren juntas una sola vez

#### Scenario: Vencimiento con pago incierto

- **WHEN** vence la reserva y falta evidencia suficiente de ausencia de pago o el pago sigue incierto
- **THEN** el cupo se mantiene y la solicitud queda pendiente de conciliación sin avanzar a atención

#### Scenario: Hechos de liberación de otros módulos

- **WHEN** el contrato interno recibe el hecho autorizado de publicación durable de M05 o el hecho autorizado de devolución completada
- **THEN** libera el cupo ocupado una sola vez con la transición autorizada
- **AND** una mera autorización o anulación de devolución sin cobro conserva el cupo
- **AND** la generación del PDF, la aprobación simulada y la primera descarga son hechos distintos de la publicación y no liberan el cupo

#### Scenario: Devolución excepcional de un expediente cerrado

- **WHEN** M04 completa una devolución autorizada de cobro tardío sobre un expediente cerrado
- **THEN** M03 registra el hecho correlacionado sin cambiar el estado terminal, el plazo ni la orden vigente
- **AND** conserva un cupo previamente liberado en ese estado y, si todavía hay un cupo ocupado, lo libera una sola vez dentro de la transacción de devolución

#### Scenario: Devolución excepcional con otro pago ordinario en trámite

- **WHEN** se completa la devolución de un cobro tardío distinto del pago ordinario que mantiene activo el trámite
- **THEN** conserva el cupo del trámite activo y registra el resultado financiero aparte sin reiniciar el plazo

#### Scenario: Cierre tras varias devoluciones excepcionales

- **WHEN** M04 completa una devolución de un expediente con varios cobros tardíos acreditados
- **THEN** M03 conserva el cupo mientras quede un cobro sin resolver y lo libera una sola vez al completar el cierre definitivo permitido
- **AND** conserva los hechos financieros y cualquier estado terminal previo

#### Scenario: Cancelación manual del propietario sin pago definitivo

- **WHEN** el solicitante con sesión completa confirma una cancelación sobre su expediente y M04 acredita ausencia definitiva de pago
- **THEN** se confirma una sola transición a SOL-CERRADA-SIN-PAGO y se libera una sola vez el cupo ocupado dentro de la misma transacción
- **AND** los reintentos recuperan el resultado original y se conservan la orden, el historial y la auditoría

#### Scenario: Cancelación ajena, pagada o incierta

- **WHEN** se intenta cancelar un expediente ajeno, con pago acreditado o sin evidencia suficiente de ausencia de pago
- **THEN** el servidor deniega el cierre, conserva cupo y registros y deja las operaciones inciertas sujetas a conciliación
- **AND** el desistimiento tras pago no da lugar a una devolución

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
