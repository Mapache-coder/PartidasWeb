# Delta de registro-civil-persistence

## MODIFIED Requirements

### Requirement: Persistir pagos idempotentes

El sistema SHALL conservar órdenes y estados de pago asociados al expediente y SHALL evitar efectos duplicados al reutilizar una clave de idempotencia. SHALL garantizar por SQL una sola orden sin anular y un solo cobro por expediente, conservando las referencias únicas, el importe histórico y la evidencia de intentos y órdenes anuladas (RF-04/32, RN-24/25/26).

#### Scenario: Reintentar creación de pago

- **WHEN** se repite una solicitud con la misma clave de idempotencia
- **THEN** el sistema devuelve o reutiliza el resultado previamente asociado sin crear otra operación financiera

#### Scenario: Confirmación ambigua

- **WHEN** SAT no responde o devuelve un estado no reconocido
- **THEN** el expediente no avanza a revisión y el pago queda pendiente de consulta controlada

#### Scenario: Confirmación concurrente de caja

- **WHEN** dos operaciones autorizadas compiten por registrar el pago de un expediente
- **THEN** solo una se confirma de forma consistente con su orden y con el hecho de trámite correspondiente
- **AND** un fallo parcial no deja el expediente con plazo sin el pago ordinario confirmado ni el pago ordinario sin su efecto de trámite
