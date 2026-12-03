## Why

Las órdenes y códigos SAT archivados cubren operaciones simuladas en caja. El incremento 14 permite completar nuevos pagos desde «Mis trámites» y ejecutar nuevas devoluciones autorizadas desde una bandeja del Cajero SAT, conservando las operaciones históricas y los controles financieros.

## What Changes

- Acción «Pagar S/ 13.40 (simulado)» del propietario con confirmación en servidor, seguimiento privado y recuperación de incertidumbre. Una copia, tres solicitudes activas, reserva original de 15 minutos y plazo de 48 horas desde el pago válido.
- Devolución virtual del importe total acreditado, autorizada por un administrador y ejecutada por un Cajero SAT distinto y autorizado. Conservar elegibilidad, conciliación, cupos e historial.
- Mantener las referencias y los Code 128 de operaciones históricas. Preservar el catálogo existente y los PDF emitidos.
- Constancias privadas de pago confirmado y devolución completada, con PDFsharp y Noto Sans. Catálogo controlado de motivos con justificación, evidencia y autorización administrativa.
- El alcance excluye dinero real, tarjetas, cuentas bancarias, conexiones institucionales y rediseño visual.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `simulated-sat-payments` — pago nuevo virtual y compatibilidad con caja histórica.
- `simulated-sat-refunds` — autorización, bandeja y ejecución virtuales con compatibilidad histórica.
- `citizen-requests` — integración de estados y consulta del pago sin renovar la sesión.

## Impact

M03 y M04 reutilizan sus contratos SQL, evidencia y auditoría. M06 conserva los avisos de hechos acreditados. Se mantienen .NET 9, EF Core 9, MVC modular, ambos contextos y una base física por entorno. Trazabilidad RF-03/04/13/24–26/32, HU-03/23–26/32, CU-02/12/13/18, RN-03/05/06/10/14/24–27/36–40, RNF-10, DEC-02/10.
