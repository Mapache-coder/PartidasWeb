# Delta de citizen-requests

## MODIFIED Requirements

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
