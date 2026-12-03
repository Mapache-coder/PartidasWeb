# Tareas

## 1. Persistencia y contratos

- [x] 1.1 Reconciliar el almacenamiento legado y aplicar en LocalDB desechable una migración incremental para órdenes, cobros e intentos que preserve datos e historiales y asegure las restricciones SQL (RF-04/32, RN-24/25, RNF-06).
- [x] 1.2 Integrar CT-09/12/13/14 con transacción compartida y guardas vigentes de M03. Probar la reversión de fallos parciales, los reintentos y la asociación bajo concurrencia (CP-04/23).

## 2. Orden, caja y conciliación

- [x] 2.1 Implementar generación, visualización, impresión y consulta privadas de la orden. Comprobar tarifa, independencia de datos del titular, decodificación Code 128, referencia estable y denegación de órdenes ajenas (CP-04/32).
- [x] 2.2 Implementar caja interna con concesión explícita, antifalsificación y validación de datos financieros en servidor. Probar registro único y UTC, repetición, carreras SQL y rechazo de datos incompatibles (CP-04, RNF-06).
- [x] 2.3 Integrar confirmación ordinaria, anulación, reemisión, incertidumbre, cierre y recepción autenticada de evidencia tardía de órdenes históricas. Verificar plazo, conservación de cupo y evidencia, reintentos, carreras y rechazo de comprobantes incompatibles sin reactivación (PD-02/03, CP-04/23).

## 3. Auditoría y verificación

- [x] 3.1 Integrar auditoría correlacionada y minimizada. Verificar resultados, denegaciones y comportamiento ante fallos de auditoría (RF-13, RNF-10, DEC-13).
- [x] 3.2 Compilar y ejecutar pruebas de aplicación, autorización y SQL desechable. Validar OpenSpec estrictamente y comprobar que el flujo usa exclusivamente datos y operaciones simulados.

## Evidencia de Apply

- `20261202222835_SimulatedSatPaymentsV2` se verificó en LocalDB desechable. Conservó los historiales de ambos DbContext, el expediente, las actas y el pago heredado de la prueba. Bloqueó la reversión con órdenes registradas.
- Tres pruebas SQL de SAT cubrieron emisión y cobro concurrentes, rechazo de datos incompatibles, idempotencia, plazo UTC, reemisión sin extender reserva, conciliación tardía, cierre por ausencia acreditada y reversión de efectos parciales en M03 y M04. También pasó la regresión SQL de asociación de órdenes de M03.
- La prueba HTTP de SAT cubrió propiedad, reimpresión, consulta por referencia de escáner o ingreso manual, antifalsificación, concesión explícita, revocación y fallos de auditoría. Dos regresiones HTTP de solicitudes también pasaron. Se verificaron el símbolo y el checksum contra un vector Code 128 C de referencia. Queda pendiente la comprobación con un escáner físico.
- Compilación sin advertencias ni errores, validación estricta, validador documental y comprobación de diferencias correctos. Se reutilizó el catálogo sin regenerar los PDF.
- Corrección de cierre. Aprobaron las tres pruebas afectadas, dos en LocalDB desechable y una HTTP. Confirmaron evidencia sellada tras anulación y cierre, repetición concurrente, rechazo de emisor y datos incompatibles, conservación de la orden vigente y ausencia de cobro adicional, reapertura, plazo nuevo o recuperación de cupos. Se reutilizaron el historial y sus restricciones sin migración adicional.
