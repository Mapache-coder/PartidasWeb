# 07. Requisitos no funcionales — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo del MVP. Conserva RNF-01 a RNF-05 y añade RNF-06 a RNF-12. Las metas cuantitativas no aprobadas se identifican como propuestas PD-09; no constituyen resultados, garantías ni SLA institucionales. Arquitectura: monolito modular con ASP.NET Core MVC en un único proyecto web .NET 9.

## 1. Catálogo de requisitos

| ID | Categoría | Requisito y criterio de aceptación | Atributos | Restricciones | Drivers | Requisito general |
| --- | --- | --- | --- | --- | --- | --- |
| RNF-01 | Rendimiento | Medir por operación interna seleccionada (búsqueda, bandeja, seguimiento, reportes); meta p95 menor a 2 s con carga y errores documentados. | AC-02 | RC-02, RC-08 | DA-01, DA-05 | REQ-NF-02 |
| RNF-02 | Seguridad y auditoría | HTTPS en Azure; autorización por rol y recurso, protección contra CSRF, abuso de consultas y entradas inválidas; eventos con actor, UTC, recurso, acción, resultado y correlación sin secretos. Ningún acceso indebido en pruebas negativas. | AC-01, AC-09 | RC-04, RC-09 | DA-02, DA-06 | REQ-NF-01, REQ-NF-08 |
| RNF-03 | Disponibilidad y portabilidad | Conservar estado confirmado ante fallos; reanudar operaciones sin duplicarlas; medir disponibilidad en ventana acordada y probar compatibilidad de navegadores. 99,5 % sigue como umbral candidato. | AC-03, AC-10 | RC-02, RC-08 | DA-04, DA-05 | REQ-NF-03, REQ-NF-07 |
| RNF-04 | Mantenibilidad y recuperabilidad | Módulos delimitados, contratos internos, dependencias sin ciclos, controladores delgados, migraciones controladas y restauración de SQL y archivos comprobable. No exige OCR ni Redis. | AC-03, AC-04 | RC-01, RC-03, RC-05, RC-06 | DA-03, DA-09 | REQ-NF-03, REQ-NF-04 |
| RNF-05 | Accesibilidad | Objetivo WCAG 2.2 AA en recorridos seleccionados; teclado, foco visible, etiquetas, contraste, errores comprensibles y adaptación en ambos temas. | AC-05 | RC-10 | DA-04, DA-08 | REQ-NF-05 |
| RNF-06 | Consistencia y concurrencia | Control atómico de tres cupos activos, confirmación de pago, clave registral, asignación activa por etapa y devolución de uso único; cero violaciones en pruebas concurrentes. | AC-06 | RC-03, RC-11, RC-12 | DA-02, DA-05 | REQ-NF-06 |
| RNF-07 | Integridad documental | Preservar origen, versión, PDF privado, evidencia de aprobación simulada y SHA-256 de bytes finales. Publicar solo si el archivo es recuperable e íntegro. | AC-01, AC-06 | RC-03, RC-04, RC-12 | DA-07 | REQ-NF-01, REQ-NF-06 |
| RNF-08 | Usabilidad | Confirmación de partida y precio antes del pago; mostrar estado, plazo y acciones requeridas; navegación responsive morada claro/oscuro sin pérdida de datos ni permisos. | AC-07, AC-05 | RC-10, RC-11 | DA-01, DA-08 | REQ-NF-05 |
| RNF-09 | Interoperabilidad | Adaptadores sustituibles para SAT, RENIEC, correo, firma, archivos e IA. Contratos probados con dobles de prueba; no exigir credenciales institucionales reales en demo. | AC-08 | RC-07, RC-12 | DA-04, DA-09 | REQ-NF-04, REQ-NF-07 |
| RNF-10 | Testeabilidad y observabilidad | Pruebas unitarias y de integración de invariantes y recorridos críticos; errores correlacionables, resultados reproducibles y logs sin datos sensibles. | AC-09 | RC-05, RC-09 | DA-02, DA-09 | REQ-NF-08 |
| RNF-11 | Despliegue y costes | Ejecutar la misma aplicación localmente y en Azure; configuración por ambiente y secretos fuera de Git; inventariar recursos, verificar cuotas y retirar recursos facturables al finalizar la demo. | AC-10 | RC-02, RC-06, RC-08, RC-13 | DA-03, DA-09 | REQ-NF-07 |
| RNF-12 | Protección de identidad y sesiones | Identity gestiona credenciales y tokens; confirmación y segundo paso por correo para ciudadanos; caducidad, uso único, límites y revocación según política; no conceder sesión completa con verificación fallida. | AC-01 | RC-04, RC-09 | DA-06 | REQ-NF-01 |

## 2. Medición y aceptación

| Medición | Método y evidencia | Meta o condición |
| --- | --- | --- |
| Rendimiento (RNF-01) | Medir p95 y registrar muestras, operación y mezcla de carga. | 50 usuarios virtuales y p95 < 2 s. Perfil de capacidad de 1.000 actas, 750 digitalizadas. Duración, mezcla y fallos < 1 % siguen como propuestas. |
| Dependencias (RNF-01, RNF-09) | Medir por separado correo, IA, carga/descarga de PDF, arranque en frío y emisión simulada. | No se les aplica automáticamente el umbral de consultas internas. Simular indisponibilidad y comprobar degradación controlada. |
| Disponibilidad (RNF-03) | Tiempo disponible observable / tiempo total observable × 100; registrar alcance, sondeos, interrupciones y tratamiento del mantenimiento antes de medir. | Propuesta PD-09: 99,5 % en la ventana acordada, no SLA anual. Si se observan 24 h completas, equivale a como máximo 7,2 min de indisponibilidad. |
| Recuperación (RNF-04) | Restaurar copia de SQL y archivos en ambiente aislado; contrastar referencias, hashes, estados de pagos y devoluciones. | Restauración coherente demostrada; medir RPO 1 h y RTO 2 h; retención pendiente. |
| Seguridad (RNF-02, RNF-12) | Intentos de acceso ajeno, escalamiento de rol, manipulación de ID, CSRF, códigos inválidos/reutilizados y recuperación; revisar logs. | Cero accesos indebidos y ninguna sesión completa sin segundo paso ciudadano; parámetros de correo PD-05. |
| Concurrencia (RNF-06) | Peticiones sincronizadas por último cupo, pago repetido, clave duplicada, asignación y cobro de devolución; comprobar persistencia final. | Cero violaciones de invariantes. Repetición de confirmación conserva un único efecto. |
| Documentos (RNF-07) | Preparación obsoleta, PDF final alterado, firmante ajeno y fallo de almacenamiento. | Bloquear publicación o descarga; comprobar versión, modo, evidencia y SHA-256 de bytes finales. |
| Accesibilidad/usabilidad (RNF-05, RNF-08) | Recorridos por teclado y móvil en ambos temas; revisar contraste, foco, etiquetas, errores y confirmación. | Registrar pantalla, navegador, tamaño, resultado y defecto. Objetivo WCAG 2.2 AA, no certificación. |
| Arquitectura (RNF-04, RNF-09) | Revisar referencias entre módulos, sustituir adaptador por doble y ejecutar compilación/pruebas. | Sin ciclos ni acceso directo injustificado a persistencia de otro módulo; contratos internos y único despliegue. |
| Despliegue (RNF-11) | Prueba de humo local y Azure, datos ficticios, SQL y Blob privado, configuración segura; verificar retirada de recursos. | Recorrido integral operativo, sin secretos en Git. Disponibilidad de runtime .NET 9 y cuotas pendiente de verificar; no aprobar producción sin versión soportada. |

La aceptación de despliegue se evalúa transversalmente en 20 y 19.

| RNF | Prueba transversal | Alcance |
| --- | --- | --- |
| RNF-11 | CP-NF-11 | Prueba de humo local/Azure, configuración segura y retirada de recursos. |

Las respuestas 4xx esperadas en pruebas negativas se registran aparte de fallos inesperados. Una buena latencia no compensa vulneraciones de seguridad o integridad. Los parámetros de carga, navegadores (candidatos Edge, Chrome, Firefox y móvil), sondas y tolerancias requieren confirmación PD-09. El plazo máximo de 48 horas consecutivas del trámite es una regla funcional RF-23, no una métrica de latencia ni disponibilidad. El escalamiento sigue pendiente..

## 3. Matriz de cobertura de historias

Referencias a los casos de uso del documento 08 actualizado y al catálogo RF del documento 03. RF-16/HU-12 y RF-10 son diferidos; su trazabilidad no obliga a implementarlos en el MVP.

| Historia | Actor | RF | RNF | Atributos | Restricciones | Drivers | Casos de uso | Evidencia de aceptación |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| HU-01 | ACT-01, ACT-09 | RF-02 | RNF-01, RNF-02, RNF-08 | AC-01, AC-02, AC-05, AC-07, AC-09 | RC-02, RC-04, RC-08, RC-09, RC-10, RC-11 | DA-01, DA-02, DA-05, DA-06, DA-08 | CU-01 | Se muestran coincidencias mínimas permitidas; no se expone el PDF ni actas restringidas. Sin coincidencia indexada no se habilita solicitud ni pago. |
| HU-02 | ACT-01 | RF-03 | RNF-02, RNF-06, RNF-08 | AC-01, AC-05, AC-06, AC-07, AC-09 | RC-03, RC-04, RC-09, RC-10, RC-11, RC-12 | DA-01, DA-02, DA-05, DA-06, DA-08 | CU-01 | Se registra solicitante, acta, una copia y tarifa S/ 13.40; se crea una solicitud pendiente de pago y se valida máximo tres activas en total, incluso concurrentemente. |
| HU-03 | ACT-01 | RF-04 | RNF-02, RNF-06, RNF-09 | AC-01, AC-06, AC-08, AC-09 | RC-03, RC-04, RC-07, RC-09, RC-11, RC-12 | DA-02, DA-04, DA-05, DA-06, DA-09 | CU-02 | El servidor valida importe y confirmación; una transacción no se procesa dos veces. Sin pago confirmado no se deriva a atención. |
| HU-04 | ACT-02 | RF-05, RF-22 | RNF-02, RNF-06, RNF-07 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06, DA-07 | CU-03, CU-10 | Se registra aprobación, observación o imposibilidad motivada; si no existe solución se evalúa devolución. Las actas aptas derivadas directamente a firma no requieren esta revisión. |
| HU-05 | ACT-03 | RF-06 | RNF-02, RNF-07 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-12 | DA-02, DA-06, DA-07 | CU-04 | Solo firmante asignado con pago confirmado, versión vigente y sin devolución incompatible. Una emisión simulada privada, marcada y auditable. |
| HU-06 | ACT-01 | RF-07 | RNF-02, RNF-05, RNF-07 | AC-01, AC-05, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-10, RC-12 | DA-02, DA-04, DA-06, DA-07, DA-08 | CU-04 | Solo el solicitante autorizado accede al PDF de prueba íntegro; QR incorporado al preparar; no se cobra por redescarga. |
| HU-07 | ACT-02, ACT-04 | RF-08, RF-09, RF-10 | RNF-01, RNF-02, RNF-10 | AC-01, AC-02, AC-09 | RC-02, RC-04, RC-05, RC-08, RC-09 | DA-01, DA-02, DA-05, DA-06, DA-09 | CU-05 | Filtros, periodo y cálculo identificables; reportes de volumen, estados y plazos; acceso auditado. Exportación sujeta a definición posterior. |
| HU-08 | ACT-04 | RF-11, RF-12, RF-13, RF-29 | RNF-02, RNF-10, RNF-12 | AC-01, AC-09 | RC-04, RC-05, RC-09 | DA-02, DA-06, DA-09 | CU-06 | Operaciones protegidas y auditadas; no se aceptan roles desde registro público; administrar no concede firma ni caja automáticamente. |
| HU-09 | ACT-02 | RF-14 | RNF-02, RNF-08, RNF-10 | AC-01, AC-05, AC-07, AC-09 | RC-04, RC-05, RC-09, RC-10, RC-11 | DA-01, DA-02, DA-06, DA-08, DA-09 | CU-07 | Motivo y acción requerida registrados; ciudadano recibe alerta; política de plazo de subsanación pendiente sin extender automáticamente el plazo general. |
| HU-10 | ACT-01 | RF-14 | RNF-02, RNF-06, RNF-08 | AC-01, AC-05, AC-06, AC-07, AC-09 | RC-03, RC-04, RC-09, RC-10, RC-11, RC-12 | DA-01, DA-02, DA-05, DA-06, DA-08 | CU-07 | Solo el solicitante autorizado responde; evidencia versionada, retorna a revisión sin nuevo pago. |
| HU-11 | ACT-01 | RF-15 | RNF-03, RNF-08 | AC-03, AC-05, AC-07, AC-10 | RC-02, RC-08, RC-10, RC-11 | DA-01, DA-04, DA-05, DA-08 | CU-07, CU-11 | Las notificaciones internas permanecen disponibles aunque no se consulten, sin depender de correo para los estados del trámite. |
| HU-12 | ACT-02 | RF-16 | RNF-04, RNF-07 | AC-01, AC-03, AC-04, AC-06 | RC-01, RC-03, RC-04, RC-05, RC-06, RC-12 | DA-03, DA-07, DA-09 | CU-08 | Diferida: si se incorpora OCR, mostrar fuente y confianza y exigir revisión humana. El MVP funciona sin OCR. |
| HU-13 | ACT-01 | RF-01, RF-11, RF-34 | RNF-02, RNF-09, RNF-12 | AC-01, AC-08, AC-09 | RC-04, RC-07, RC-09, RC-12 | DA-02, DA-04, DA-06, DA-09 | CU-09, CU-01 | Identidad contrastada con RENIEC simulado; correo confirmado; recuperación mediante enlace temporal de un solo uso, respuesta genérica y nueva contraseña gestionada por Identity. |
| HU-14 | ACT-02 | RF-17 | RNF-06, RNF-07 | AC-01, AC-06 | RC-03, RC-04, RC-11, RC-12 | DA-02, DA-05, DA-07 | CU-03, CU-08 | Clave registral única impide confirmar duplicado exacto; coincidencia no exacta exige revisión sin fusión automática. |
| HU-15 | ACT-01 | RF-18, RF-34 | RNF-09, RNF-12 | AC-01, AC-08 | RC-04, RC-07, RC-09, RC-12 | DA-04, DA-06, DA-09 | CU-09 | Sin correo confirmado no se permite solicitar; token válido activa una sola cuenta; token inválido no activa. |
| HU-16 | ACT-01 | RF-11, RF-19, RF-34 | RNF-02, RNF-12 | AC-01, AC-09 | RC-04, RC-09 | DA-02, DA-06 | CU-09 | Contraseña válida no crea sesión completa antes del código correcto; código expirado o reutilizado no concede acceso; intentos limitados. |
| HU-17 | ACT-01 | RF-03, RF-12, RF-33 | RNF-02, RNF-06 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06 | CU-01 | Se diferencia titular de solicitante y registra quién solicita; no se habilita una partida restringida. |
| HU-18 | ACT-02 | RF-21 | RNF-03, RNF-06 | AC-03, AC-06, AC-10 | RC-02, RC-03, RC-08, RC-11, RC-12 | DA-02, DA-04, DA-05 | CU-10 | Solo personal habilitado recibe asignación; queda trazabilidad y si nadie está disponible permanece en cola. |
| HU-19 | ACT-03 | RF-21, RF-22 | RNF-06, RNF-07 | AC-01, AC-06 | RC-03, RC-04, RC-11, RC-12 | DA-02, DA-05, DA-07 | CU-10, CU-04 | Pago confirmado y documento apto permiten preparación y derivación automática; documento no apto requiere trabajador. |
| HU-20 | ACT-02 | RF-20 | RNF-02, RNF-07 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-12 | DA-02, DA-06, DA-07 | CU-08 | Se conserva original privado, metadatos, hash y versión; solo tras verificación queda apto. |
| HU-21 | ACT-01 | RF-23 | RNF-01, RNF-02, RNF-08 | AC-01, AC-02, AC-05, AC-07, AC-09 | RC-02, RC-04, RC-08, RC-09, RC-10, RC-11 | DA-01, DA-02, DA-05, DA-06, DA-08 | CU-11 | Solo ve sus trámites; fecha límite de 48 horas consecutivas desde pago confirmado; disponibilidad del PDF se refleja en el estado. |
| HU-22 | ACT-02, ACT-03, ACT-04 | RF-09, RF-15, RF-23 | RNF-03, RNF-08 | AC-03, AC-05, AC-07, AC-10 | RC-02, RC-08, RC-10, RC-11 | DA-01, DA-04, DA-05, DA-08 | CU-11 | Se calcula plazo desde pago; vencimiento genera alerta y no elimina ni cancela automáticamente el trámite. |
| HU-23 | ACT-02 | RF-05, RF-24 | RNF-02, RNF-06 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06 | CU-03, CU-12 | Se registra motivo y evidencia, se vincula al pago y se somete a autorización; no se genera devolución de un pago inexistente. |
| HU-24 | ACT-04 | RF-24 | RNF-02, RNF-06 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06 | CU-12 | Propuesta: únicamente responsable autorizado aprueba; importe coincide con pago y se genera una orden única con código de barras. |
| HU-25 | ACT-01 | RF-25 | RNF-02, RNF-06 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06 | CU-12 | Orden autorizada identifica beneficiario, importe y código; documento marcado como prueba sin valor monetario. |
| HU-26 | ACT-10 | RF-26 | RNF-02, RNF-06, RNF-10 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-05, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06, DA-09 | CU-13 | Se valida beneficiario, importe y estado en servidor; dos intentos concurrentes solo permiten un registro exitoso. |
| HU-27 | ACT-08 | RF-27 | RNF-02, RNF-07 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-12 | DA-02, DA-06, DA-07 | CU-14 | Se muestra información mínima, sin acceso al acta completa; código desconocido o emisión anulada no se presenta como válida. |
| HU-28 | ACT-09, ACT-01 | RF-28 | RNF-03, RNF-08, RNF-09 | AC-03, AC-05, AC-07, AC-08, AC-10 | RC-02, RC-07, RC-08, RC-10, RC-11, RC-12 | DA-01, DA-04, DA-05, DA-08, DA-09 | CU-15 | Respuestas basadas en contenido autorizado; no aprueba, paga ni firma; si falla IA existe orientación de respaldo. |
| HU-29 | ACT-04 | RF-29 | RNF-02, RNF-06, RNF-10 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-05, RC-09, RC-11, RC-12 | DA-02, DA-05, DA-06, DA-09 | CU-16 | Tarifa inicial única S/ 13.40; cambios autorizados y auditados no alteran pagos históricos; disponibilidad afecta asignaciones nuevas. |
| HU-30 | ACT-09, ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | RF-30 | RNF-05, RNF-08 | AC-05, AC-07 | RC-10, RC-11 | DA-01, DA-04, DA-08 | CU-17 | Vistas adaptables y legibles en ambos temas; cambiar tema no modifica permisos ni datos de negocio. |
| HU-31 | ACT-03 | RF-06, RF-31 | RNF-02, RNF-07 | AC-01, AC-06, AC-09 | RC-03, RC-04, RC-09, RC-12 | DA-02, DA-06, DA-07 | CU-04 | Se registra motivo y se devuelve a preparación; no se habilita descarga hasta nueva revisión y aprobación simulada. |
| HU-32 | ACT-01 | RF-04, RF-32 | RNF-02, RNF-06, RNF-08 | AC-01, AC-05, AC-06, AC-07, AC-09 | RC-03, RC-04, RC-09, RC-10, RC-11, RC-12 | DA-01, DA-02, DA-05, DA-06, DA-08 | CU-18 | Solo consulta sus pagos; muestra importe histórico y estado confirmado por proveedor simulado; fallo o incertidumbre no se presenta como éxito. |

## 4. Pendientes y control SDD

Aplicar las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md). Quedan por verificar proveedores, medición, recuperación, biblioteca de PDF y detalles físicos. La matriz 20 es la fuente de vínculos HU/RF y el documento 07 aporta vínculos de calidad y casos de uso.
