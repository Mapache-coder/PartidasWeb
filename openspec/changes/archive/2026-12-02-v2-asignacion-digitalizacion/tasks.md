# Tareas

## 1. Reglas y persistencia

- [x] 1.1 Incorporar las reglas aprobadas de carga activa, disponibilidad, reasignación, desempate final y aptitud (PD-01/06).
- [x] 1.2 Preparar la persistencia incremental de cola, asignaciones, historial y referencias preparadas. Probar en LocalDB desechable la preservación del catálogo e historiales y la unicidad por solicitud y etapa (RNF-06, CP-21).

## 2. Enrutamiento y atención

- [x] 2.1 Integrar la confirmación ordinaria de M04 y la clasificación de M02. Comprobar ruta apta, cola manual para no aptas y físicas, y exclusión de pagos no confirmados o en conciliación excepcional (CT-06/09/14, CP-20/22).
- [x] 2.2 Implementar el despacho durable y concurrente por fecha límite, carga activa y tiempo sin asignación. Probar cola sin personal, empates, permisos revocados, reinicio y carreras con conexiones SQL separadas (CT-04/10, CP-21/23).
- [x] 2.3 Restringir bandeja y PDF a la asignación vigente. Implementar recuperación, carga y revisión versionadas privadas y verificar que las denegaciones y fallos no dejan referencias expuestas ni escrituras parciales (CT-07/11/26, CP-05/20).
- [x] 2.4 Preparar y revalidar la referencia versionada para firma futura. Verificar vigencia, hash, recuperación, concurrencia, bloqueo y nueva preparación autorizada, conservando plazo e hitos de 24/36 horas (CT-17, CP-22/23).

## 3. Auditoría y verificación

- [x] 3.1 Verificar auditoría correlacionada, compilar y ejecutar pruebas dirigidas de autorización, documentos y SQL desechable. Validar OpenSpec, conservar las 134 actas y los 100 PDF y comprobar las exclusiones de firma, entrega, devoluciones y comunicaciones (RF-13, RNF-06/10).

## Evidencia de Apply

- `20261203005228_PaidRequestProcessingV2` se probó en LocalDB desechable. Agrega cola, disponibilidad e historial y conserva el catálogo y ambos historiales.
- Tres pruebas dirigidas verificaron la derivación inmediata tras pago, exclusión de estados no confirmados, cola persistente, prioridad y desempates, reasignación concurrente y permiso revocado, carga y descarga privadas, revisión y plazo original. Dos regresiones relacionales de SAT confirmaron unicidad y conciliación sin derivación ordinaria.
- Compilación sin advertencias ni errores, validación estricta, validador documental y comprobación de diferencias correctos. Se reutilizó el catálogo, sin regenerar sus 134 actas y 100 PDF.
- Corrección de cierre. Aprobaron tres pruebas afectadas en LocalDB desechable. Verificaron PDF válido, observado, sustituido, ausente y alterado, lecturas concurrentes, auditoría y nueva preparación autorizada con cupo, pago y plazo conservados. Se reutilizó la persistencia existente sin otra migración.
