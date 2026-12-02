# Tareas

## 1. Contratos y persistencia

- [ ] 1.1 Confirmar el archivado de v2-catalogo-registral, reconciliar los deltas con la base consolidada y verificar elegibilidad y vínculo no exclusivo sobre el catálogo existente de 134 actas y 100 PDF (RF-03/33, CT-06/08, CP-33).
- [ ] 1.2 Incorporar persistencia incremental de expediente, referencia registral, tarifa histórica, idempotencia, revisión y ocupaciones bajo AuditoriaDbContext. Verificar compatibilidad de datos e historiales y restricciones SQL de cupos y unicidad activa por solicitante y acta (RN-20/27, RNF-06).

## 2. Alta, cupos y seguimiento

- [ ] 2.1 Implementar el alta ciudadana de una copia, con elegibilidad y confirmación en servidor, sesión completa, antifalsificación y tarifa de 13.40 PEN. Verificar acta propia, tercero permitido, rechazo por falta de elegibilidad y reintentos sin mutar el catálogo (CP-03/33).
- [ ] 2.2 Implementar reserva de 15 minutos, control transaccional de tres cupos, rechazo por duplicidad activa y cierre automático con evidencia suficiente. Verificar carreras por último cupo, duplicidad y confirmación contra cierre. Probar retención ante incertidumbre, nueva solicitud tras cierre y liberación idempotente según las tres causas aprobadas (PD-02, CP-03/04, RNF-06).
- [ ] 2.3 Implementar listado y detalle por solicitante. Verificar acceso propio, rechazo directo a expediente ajeno y rechazo con sesión incompleta o revocada (PD-01/05, RF-23/33).

## 3. Transiciones, integración y auditoría

- [ ] 3.1 Preparar CT-09/12/13/14 y probar con hechos internos ficticios pago, publicación y devolución. Cubrir conflictos de versión, confirmación idempotente, plazo de 48 horas desde la confirmación válida, retención ante incertidumbre y conservación de evidencia tardía para conciliación excepcional (CP-04/23, ET-02/03).
- [ ] 3.2 Integrar auditoría y verificar éxitos, denegaciones previas a MVC, conflictos de cupo o revisión, fallos de auditoría y ausencia de datos sensibles (RF-13, RNF-10, DEC-13).
- [ ] 3.3 Ejecutar la compilación, pruebas de aplicación y regresiones de autorización, pruebas concurrentes en SQL Server desechable y validación estricta. Comprobar que quedan fuera cobros, asignación, digitalización, firma y devoluciones.
