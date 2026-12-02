# Tareas

## 1. Persistencia y contratos

- [ ] 1.1 Reconciliar el almacenamiento legado, aprobar los puntos pendientes antes de habilitar sus flujos y diseñar migración incremental para órdenes, pagos e intentos. Verificar datos e historiales y restricciones SQL en LocalDB desechable (RF-04/32, RN-24/25, RNF-06).
- [ ] 1.2 Integrar CT-09/12/13/14 con transacción compartida y guardas vigentes de M03. Probar la reversión de fallos parciales, los reintentos y la asociación bajo concurrencia (CP-04/23).

## 2. Orden, caja y conciliación

- [ ] 2.1 Implementar generación, visualización, impresión y consulta privadas de la orden. Comprobar tarifa, independencia de datos del titular, decodificación Code 128, referencia estable y denegación de órdenes ajenas (CP-04/32).
- [ ] 2.2 Implementar caja interna con concesión explícita, antifalsificación y validación de datos financieros en servidor. Probar registro único y UTC, repetición, carreras SQL y rechazo de datos incompatibles (CP-04, RNF-06).
- [ ] 2.3 Integrar confirmación ordinaria, incertidumbre, cierre con ausencia definitiva y conciliación tardía. Comprobar 48 horas desde el hecho confirmado, retención de cupo, conservación de evidencia y ausencia de reactivación automática (PD-02/03, CP-04/23).

## 3. Auditoría y verificación

- [ ] 3.1 Integrar auditoría correlacionada y minimizada. Verificar resultados, denegaciones y comportamiento ante fallos de auditoría (RF-13, RNF-10, DEC-13).
- [ ] 3.2 Compilar y ejecutar pruebas de aplicación, autorización y SQL desechable. Validar OpenSpec estrictamente y comprobar que el flujo usa exclusivamente datos y operaciones simulados.
