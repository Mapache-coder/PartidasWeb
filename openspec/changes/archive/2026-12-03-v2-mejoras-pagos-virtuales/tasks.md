## 1. Contratos y compatibilidad

- [x] 1.1 Identificar modalidad en servidor y conservar órdenes, códigos, cobros y autorizaciones históricas. Justificar y probar una migración incremental solo si se necesita (RF-04/25/32).
- [x] 1.2 Integrar el proveedor simulado con evidencia verificable y el contrato M03–M04. Proteger la acreditación, cupo y plazo mediante las transacciones y restricciones vigentes (RF-03/04/23/32).

## 2. Pago virtual

- [x] 2.1 Implementar la acción privada de pago, el seguimiento del estado persistido y la constancia de pago. Comprobar propiedad, antifalsificación y consulta automática sin renovar sesión (RF-04/12/32).
- [x] 2.2 Recuperar intentos inciertos y validar carreras con suspensión, cancelación, vencimiento y confirmación tardía (RF-04/13/32).

## 3. Devolución virtual

- [x] 3.1 Reutilizar autorización administrativa, justificación, evidencia y conciliación. Incorporar los seis motivos controlados y la bandeja para Cajero SAT distinto del aprobador (RF-24/25/26).
- [x] 3.2 Ejecutar y recuperar una sola devolución íntegra por cobro elegible y permitir descargar su constancia. Comprobar privacidad, auditoría y cupos ante concurrencia e incertidumbre (RF-13/24–26).

## 4. Verificación

- [x] 4.1 Verificar caja histórica, avisos, indicadores financieros y descargas. Ejecutar compilación, pruebas dirigidas en LocalDB desechable, auditoría NuGet, OpenSpec estricto, validador documental y `git diff --check`.

## Evidencia

- Migración incremental `20261203194759_VirtualSatV2` y modelo EF sin cambios pendientes. Los historiales conservan la compatibilidad de solicitudes, órdenes y códigos previos.
- 11 pruebas relacionales en LocalDB desechable y 5 pruebas HTTP en loopback. Cubren reserva, propiedad, antifalsificación, carreras, suspensión, ausencia definitiva, conciliación tardía, separación de funciones y relevo de cajero, constancias, avisos, indicadores, códigos históricos y consultas sin renovación de sesión.
- Compilación sin advertencias ni errores. Auditoría NuGet sin vulnerabilidades informadas. OpenSpec estricto, validador documental y `git diff --check` correctos.
- Verificación de cierre. Nueve pruebas dirigidas aprobadas en LocalDB desechable, incluida HTTP con antifalsificación válida. Comprueban rechazo de campos financieros sin efectos, pago legítimo, orden temporal del cierre, revalidación del motivo, preservación del pago ordinario y compatibilidad de evaluaciones históricas.
