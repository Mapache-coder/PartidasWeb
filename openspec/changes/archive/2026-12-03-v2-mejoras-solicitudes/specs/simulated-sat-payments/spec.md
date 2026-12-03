# Evidencia SAT para cancelación ciudadana

## MODIFIED Requirements

### Requirement: Conservar incertidumbre y evidencia tardía

M04 SHALL conservar la referencia, intento y resultado incierto, consultar la misma orden antes de cualquier reintento y entregar a M03 solo hechos acreditados. SHALL preservar evidencia auténtica tardía para conciliación excepcional sin reapertura ni recuperación automática de cupo (PD-02, RN-14/26/27).

#### Scenario: Incertidumbre al vencer

- **WHEN** el resultado es incierto y pasa el vencimiento de la reserva
- **THEN** se conserva la orden y el cupo y la solicitud sigue sin plazo ni habilitación para atención
- **AND** ninguna orden nueva sustituye la referencia pendiente

#### Scenario: Cierre con evidencia suficiente

- **WHEN** una reserva vencida cuenta con ausencia definitiva de pago acreditada por el contrato
- **THEN** la transición de cierre y la liberación ocurren juntas una vez

#### Scenario: Pago tardío verificado

- **WHEN** llega evidencia auténtica tardía, incluso después del cierre
- **THEN** se conserva la evidencia correlacionada para conciliación excepcional sin reabrir el expediente ni habilitar atención automáticamente
- **AND** cuando se acredita un cobro tardío M04 entrega a la conciliación de devoluciones su evidencia persistida y el vínculo verificable con el cobro acreditado

#### Scenario: Evidencia auténtica para una orden histórica

- **WHEN** caja con concesión presenta un comprobante protegido por el SAT simulado tras el vencimiento, anulación o cierre
- **THEN** se contrastan origen, orden histórica, expediente, referencia, importe, moneda e instante UTC y se conserva la evidencia una sola vez
- **AND** una repetición equivalente recupera el resultado, una referencia incompatible se rechaza y la orden actual, el estado, el cupo y el plazo permanecen intactos
- **AND** no se registra otro cobro y la solicitud queda identificada para conciliación excepcional

#### Scenario: Entregar evidencia a conciliación de devoluciones

- **WHEN** M04 evalúa la devolución de un cobro tardío acreditado incluso sobre una orden histórica
- **THEN** usa el importe, moneda, orden y expediente del registro financiero de origen y conserva esa evidencia con su resultado de conciliación
- **AND** la mera incertidumbre sin cobro acreditado permanece pendiente y no genera una devolución ni un nuevo cobro

#### Scenario: Cancelación concurrente con pago o vencimiento

- **WHEN** M03 solicita verificar una cancelación autorizada por el propietario, incluso en carrera con confirmación, vencimiento o asociación de orden
- **THEN** M04 revalida estado y evidencia financiera bajo los mismos bloqueos SQL y emite un hecho de ausencia definitiva solo cuando la acredita
- **AND** una confirmación previa o incierta conserva sus registros y el cupo correspondiente, y un cobro tardío acreditado queda en conciliación sin reabrir el cierre confirmado
