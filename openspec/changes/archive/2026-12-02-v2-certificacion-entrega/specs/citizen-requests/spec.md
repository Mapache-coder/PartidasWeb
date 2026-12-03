# Delta de citizen-requests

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
- **THEN** libera el cupo una sola vez con la transición autorizada
- **AND** una mera autorización o anulación de devolución sin cobro conserva el cupo
- **AND** la generación del PDF, la aprobación simulada y la primera descarga son hechos distintos de la publicación y no liberan el cupo
