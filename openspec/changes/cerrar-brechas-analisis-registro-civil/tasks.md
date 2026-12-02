# Tasks

## 1. Flujo principal y acceso a datos

- [x] 1.1 Actualizar la matriz de auditoría con el hallazgo, evidencia, responsable por confirmar, estado y dependencia de cada decisión. Verificar que cada hallazgo del diseño esté registrado o tenga una corrección trazable.
- [x] 1.2 Conciliar RF-03, HU-04 y CU-01 a CU-07 con OpenSpec, arquitectura y las transiciones observadas. Verificar que la tabla resultante cubra pago confirmado, aprobación, rechazo, subsanación vencida y entrega, con decisiones pendientes identificadas.
- [x] 1.3 Completar actores, permisos sobre recursos y reglas de registro, acceso, baja, recuperación y RENIEC. Revisar escenarios de expediente propio y ajeno, datos visibles en búsqueda y recuperación con verificación no concluyente.
- [x] 1.4 Alinear RF-17, REQ-RC-05, CU-03, CU-08 y ERR-04 con la especificación de persistencia. Verificar que un duplicado exacto y una coincidencia de titulares se documenten con resultados diferentes.

## 2. Integraciones y operación funcional

- [x] 2.1 Vincular el caso de pago al contrato SAT y describir cálculo de tasa, conciliación y excepciones aplicables. Verificar escenarios de confirmación, rechazo, respuesta ambigua y reintento sin doble efecto.
- [x] 2.2 Documentar la secuencia de generación, firma, validación, descarga y consulta pública. Revisar los escenarios de firma válida, fallo de proveedor, descarga autorizada y QR con datos mínimos.
- [x] 2.3 Conciliar tipos de acta, precondiciones de digitalización, límites de carga y campos OCR. Revisar escenarios de original disponible, archivo no admitido, lectura incompleta y validación humana.
- [x] 2.4 Precisar reportes, exportaciones, alertas y consulta de auditoría. Verificar ejemplos de cálculo con fechas de corte y el evento esperado para consulta, exportación y acceso denegado.

## 3. Calidad, continuidad y trazabilidad

- [x] 3.1 Alinear atributos, restricciones, drivers y RNF. Verificar que rendimiento, disponibilidad y accesibilidad tengan método de medición y condiciones de aceptación, con cualquier aprobación requerida registrada en la matriz.
- [x] 3.2 Completar el protocolo documental de respaldo y restauración. Verificar que identifique activos, responsables, retención, RPO/RTO y evidencia de restauración; registrar como pendientes los valores sujetos a aprobación.
- [x] 3.3 Completar las referencias entre actores, historias, RF, RNF, casos y evidencia. Ajustar el validador para detectar IDs repetidos en un archivo y enlaces obligatorios ausentes, y verificarlo con casos negativos aislados.
- [x] 3.4 Ejecutar el validador sobre el conjunto actualizado y la validación estricta de OpenSpec. Revisar el diff y confirmar que las decisiones que cambien comportamiento tengan un cambio OpenSpec identificado.
