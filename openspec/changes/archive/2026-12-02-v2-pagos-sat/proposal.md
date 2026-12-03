# Propuesta

## Why

M03 ya conserva el cupo, protege la asociación de una orden y fija el plazo a partir de un hecho interno de pago confirmado. M04 necesita completar el circuito simulado con una orden imprimible y una caja autorizada que registre ese hecho una sola vez.

## What Changes

- Crear o recuperar una orden SAT simulada por solicitud elegible, para una copia y S/ 13.40 PEN. Darle una referencia única y representarla con un código Code 128 válido. El ciudadano propietario puede ver e imprimir la orden y consultar el resultado.
- Habilitar una caja simulada para el Cajero SAT con concesión explícita. Validar orden, expediente, cupo, importe y moneda en servidor. Registrar un único pago confirmado, con referencia única y fecha UTC, incluso ante concurrencia o reintentos.
- Entregar a M03 el hecho verificado mediante CT-09/12/13/14 y conservar el plazo de 48 horas consecutivas desde el pago confirmado. Conservar orden, cupo y evidencia bajo incertidumbre. Retener la evidencia tardía para conciliación excepcional, sin reactivación automática.
- Vencer la orden con la reserva original. Solo reemitir tras anulación definitiva sin pago y dentro de esa misma reserva. Conservar la evidencia de cobros tardíos para el futuro módulo de devoluciones.
- Auditar operaciones y resultados. Quedan fuera el dinero real, las pasarelas bancarias, la asignación, la firma y las devoluciones operativas.

## Capabilities

### New Capabilities

- `simulated-sat-payments` cubre la orden imprimible, la caja y la conciliación simuladas.

### Modified Capabilities

- `registro-civil-mvc-flows` habilita la visualización de órdenes propias y el acceso separado a caja.
- `registro-civil-persistence` fija unicidad concurrente, referencias e historial de resultados.
- `citizen-requests` incorpora el origen M04 del hecho confirmado y conserva las guardas de cupo, asociación y plazo.

## Impact

- M04 posee órdenes y pagos. M03 conserva solicitudes, cupos y plazos. Usar el perfil SAT simulado ya previsto en `integration-options`.
- Mantener ASP.NET Core MVC, .NET 9, EF Core 9, una base física por entorno y los dos DbContext con sus historiales.
- RF-04/13/23/32, RN-03/05/06/08/14/24–27/40, HU-03/21/32, CU-02/11/18, CP-04/23/32, RNF-06/10, DEC-13 y PD-01/02/03. La concesión de caja para el pago se explicita para este incremento y queda separada de devolución y permisos registrales.
