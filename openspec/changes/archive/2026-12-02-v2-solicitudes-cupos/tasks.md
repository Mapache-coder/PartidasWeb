# Tareas

## 1. Contratos y persistencia

- [x] 1.1 Confirmar el archivado de v2-catalogo-registral, reconciliar los deltas con la base consolidada y verificar elegibilidad y vínculo no exclusivo sobre el catálogo existente de 134 actas y 100 PDF (RF-03/33, CT-06/08, CP-33).
- [x] 1.2 Incorporar persistencia incremental de expediente, referencia registral, tarifa histórica, idempotencia, revisión y ocupaciones bajo AuditoriaDbContext. Verificar compatibilidad de datos e historiales y restricciones SQL de cupos y unicidad activa por solicitante y acta (RN-20/27, RNF-06).

## 2. Alta, cupos y seguimiento

- [x] 2.1 Implementar el alta ciudadana de una copia, con elegibilidad y confirmación en servidor, sesión completa, antifalsificación y tarifa de 13.40 PEN. Verificar acta propia, tercero permitido, rechazo por falta de elegibilidad y reintentos sin mutar el catálogo (CP-03/33).
- [x] 2.2 Implementar reserva de 15 minutos, control transaccional de tres cupos, rechazo por duplicidad activa y cierre automático con evidencia suficiente. Verificar carreras por último cupo, duplicidad y confirmación contra cierre. Probar retención ante incertidumbre, nueva solicitud tras cierre y liberación idempotente según las tres causas aprobadas (PD-02, CP-03/04, RNF-06).
- [x] 2.3 Implementar listado y detalle por solicitante. Verificar acceso propio, rechazo directo a expediente ajeno y rechazo con sesión incompleta o revocada (PD-01/05, RF-23/33).

## 3. Transiciones, integración y auditoría

- [x] 3.1 Preparar CT-09/12/13/14 y probar con hechos internos ficticios pago, publicación y devolución. Cubrir conflictos de versión, confirmación idempotente, plazo de 48 horas desde la confirmación válida, retención ante incertidumbre y conservación de evidencia tardía. Verificar que la asociación no sustituya órdenes y que se serialice frente a la incertidumbre (CP-04/23, ET-02/03).
- [x] 3.2 Integrar auditoría y verificar éxitos, denegaciones previas a MVC, conflictos de cupo o revisión, fallos de auditoría y ausencia de datos sensibles (RF-13, RNF-10, DEC-13).
- [x] 3.3 Ejecutar la compilación, pruebas de aplicación y regresiones de autorización, pruebas concurrentes en SQL Server desechable y validación estricta. Comprobar que quedan fuera cobros, asignación, digitalización, firma y devoluciones.

## Evidencia de Apply

- El catálogo está archivado y el delta de persistencia conserva sus cuatro escenarios. Se reutiliza la evidencia archivada de 134 actas y 100 PDF. Las pruebas dirigidas emplearon actas ficticias pequeñas y no regeneraron documentos.
- `20261202182716_CitizenRequestsV2` se aplicó únicamente en LocalDB desechable. Tres pruebas SQL verificaron la migración incremental y ambos historiales, las restricciones de cupo, las carreras, la idempotencia y la trazabilidad tardía. La reversión con solicitudes nuevas quedó bloqueada.
- Siete pruebas HTTP verificaron alta, seguimiento propio, rechazo de accesos ajenos y sesiones incompletas o revocadas, antifalsificación, auditoría y regresiones de permisos. Los hechos de pago, publicación y devolución se probaron mediante el contrato interno. La compilación de la solución terminó con cero advertencias y errores.
- La corrección de cierre aprobó la nueva prueba de asociación de órdenes y las dos regresiones afectadas en LocalDB desechable. Se comprobó la carrera con incertidumbre, el rechazo de sustitución bajo incertidumbre o tras el pago y la conservación de orden, evidencia, cupo y reintentos.
