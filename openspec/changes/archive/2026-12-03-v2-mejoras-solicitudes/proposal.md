# Mejoras de solicitudes y atención

## Why

`SolicitudesCiudadanas` conserva cupos, plazos y seguimiento por propietario. `PagosSatV2` ya acredita cierres y pagos, y el despacho conserva su cola. Falta una cancelación iniciada por el ciudadano con la misma prueba de ausencia de pago, una vista de trámites vigentes e históricos y un flujo interno de subsanación.

## What Changes

- Permitir al propietario cancelar únicamente tras la acreditación definitiva del SAT simulado. Serializar el cierre con el vencimiento, la asociación de orden y el pago. Conservar cupo ante incertidumbre y evidencia tardía sin reabrir expedientes.
- Mostrar activas, recientes y archivadas en «Mis trámites». Calcular el archivo visual a las 24 horas desde el cierre impagado y a los 90 días desde la publicación. Mantener visibles los expedientes con obligaciones financieras pendientes o sin fecha fiable. Conservar historial, descargas, avisos y auditoría.
- Mostrar cupos disponibles derivados de las ocupaciones persistidas, titulares autorizados, estado y tiempo restante. Distinguir la reserva de 15 minutos del plazo de atención de 48 horas desde el pago. Presentar instantes en horario peruano y conservar UTC.
- Reutilizar la cola y la notificación institucional al administrador autorizado cuando no haya personal elegible. Permitir la subsanación interna sin reiniciar el plazo. Resolver intentos de firma o publicación pendientes y exigir revisión de la versión vigente y una nueva aprobación al corregir una preparación. Conservar las emisiones ya entregadas.

## Capabilities

### New Capabilities

Este incremento amplía los contratos vigentes de trámites, finanzas y atención.

### Modified Capabilities

- `citizen-requests` agrega cancelación, consulta de cupos y archivo visual con propiedad y privacidad vigentes.
- `simulated-sat-payments` acredita ausencia definitiva para la cancelación usando la transacción vigente.
- `paid-request-processing` amplía la cola con aviso e incorpora la subsanación interna.

## Impact

Reutilizar `SolicitudesCiudadanas`, `PagosSatV2`, `CuposSolicitudes`, `AtencionPagadaService`, `AvisosOperativos` y el historial existente de hechos y descargas. Referencias RF-03/04/05/07/13/21/23/26/33, RN-04/08/14/24–30 y HU-02/04/06/17/18/21. Se conservan la tarifa, una copia, los límites de cupo y el flujo actual de pago simulado. La pasarela virtual, el rediseño, la eliminación de expedientes y la devolución por desistimiento quedan fuera del alcance.
