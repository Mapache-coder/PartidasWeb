# 07. Requisitos No Funcionales - MuniHuamanga

| ID | Categoria | Descripcion | Metrica / estandar | Atributos / restricciones | Drivers |
| :--- | :--- | :--- | :--- | :--- | :--- |
| RNF-01 | Rendimiento | Medir consultas de actas, bandejas, reportes e indicadores bajo la carga acordada. | Percentil 95 inferior a 2 s por operación incluida en la prueba. | AC-02 | DA-01 |
| RNF-02 | Seguridad y auditoria | Registrar autenticacion, roles, cambios de estado, accesos, OCR, pagos y firma. | HTTPS, cifrado, actor, fecha, recurso, resultado y correlacion. | AC-01, RC-03, RC-04 | DA-02 |
| RNF-03 | Disponibilidad y portabilidad | Medir operaciones críticas y conservar estados ante fallos transitorios. | Disponibilidad objetivo de 99,5 % durante la ventana acordada. Compatibilidad en navegadores de la matriz aprobada. | AC-03, RC-02 | DA-04 |
| RNF-04 | Mantenibilidad y recuperabilidad | Mantener modulos desacoplados, respaldos y trazabilidad de OCR. | Version de OCR, confianza, correccion, revisor, hash y restauracion verificable. | AC-03, AC-04, RC-01, RC-03, RC-05 | DA-03 |
| RNF-05 | Accesibilidad | Permitir operar los recorridos principales con navegación por teclado, foco visible y controles y mensajes identificables. | Probar inicio de sesión, búsqueda, solicitud, subsanación y descarga con los perfiles y dispositivos acordados. | AC-05 | DA-04 |

## Medición y aceptación

| Medición | Método y evidencia | Parámetros sujetos a AUD-21 |
| --- | --- | --- |
| Rendimiento de RNF-01 | Medir desde el envío de la consulta hasta que puede usarse su resultado. Registrar p95, cantidad de muestras, fallos y configuración por operación. Una ejecución con fallos se informa junto con la latencia y requiere revisión. | Volumen por tipo de acta, concurrencia, mezcla y duración de carga, condiciones de caché y presupuesto de errores. |
| Disponibilidad de RNF-03 | Dividir el tiempo disponible por el tiempo observable incluido en la ventana y multiplicar por 100. Registrar períodos de fallo y alcance de las sondas sobre recorridos críticos. Ejemplo de cálculo con 720 h observables y 3 h de indisponibilidad: 99,58 %. | Ventana, operaciones, intervalo de sondeo, tratamiento de mantenimiento, dependencias externas y navegadores objetivo. |
| Accesibilidad de RNF-05 | Ejecutar el recorrido con teclado y verificar orden y visibilidad del foco, etiquetas y mensajes de error. Registrar pantalla, paso, dispositivo y resultado. | Criterio institucional de conformidad, dispositivos, ayudas técnicas y recorridos definitivos. |
| Protección y firma de RC-04 | Registrar pruebas de acceso propio y ajeno, minimización en búsqueda y QR, y validación del artefacto firmado. | Obligaciones y evidencias aplicables según AUD-13, AUD-18 y AUD-21. |

## Matriz de cobertura

| Historia | Actor | Requisitos funcionales | Requisitos no funcionales | Atributos | Restricciones | Drivers | Casos de uso | Evidencia de aceptación |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| HU-01 | ACT-01 | RF-02 | RNF-01 | AC-02, AC-03 | RC-01 | DA-01 | CU-01 | Coincidencia autorizada con campos mínimos y latencia medida. |
| HU-02 | ACT-01 | RF-03 | RNF-02 | AC-01, AC-03 | RC-04 | DA-01 | CU-01 | Expediente propio único con alta registrada. |
| HU-03 | ACT-01 | RF-04 | RNF-02 | AC-01, AC-03 | RC-02, RC-04 | DA-04 | CU-02 | Pago correlacionado y un único avance con confirmación repetida. |
| HU-04 | ACT-02 | RF-03, RF-05 | RNF-02 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-03 | Decisión auditada sobre la versión revisada. |
| HU-05 | ACT-03 | RF-06 | RNF-02 | AC-01, AC-04 | RC-04 | DA-03 | CU-04 | Firma validada, artefacto final, hash y certificado asociados. |
| HU-06 | ACT-01 | RF-07 | RNF-03, RNF-05 | AC-01, AC-03, AC-05 | RC-04 | DA-03, DA-04 | CU-04 | Descarga autorizada, verificación por QR y operación mediante teclado. |
| HU-07 | ACT-02 | RF-08, RF-09, RF-10 | RNF-01, RNF-02 | AC-02, AC-04 | RC-03 | DA-01, DA-02 | CU-05 | Reporte reproducible por corte, consulta y exportación auditadas. |
| HU-08 | ACT-04 | RF-11, RF-12, RF-13 | RNF-02 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-06 | Decisión registrada para casos autorizado y denegado. |
| HU-09 | ACT-02 | RF-14, RF-15 | RNF-02 | AC-01, AC-03, AC-04 | RC-04 | DA-02, DA-03 | CU-07 | Observación, plazo, alerta e historial. |
| HU-10 | ACT-01 | RF-14, RF-15 | RNF-02 | AC-01, AC-03, AC-04 | RC-04 | DA-02 | CU-07 | Respuesta versionada y retorno a revisión. |
| HU-11 | ACT-01 | RF-15 | RNF-02 | AC-01, AC-03, AC-04 | RC-04 | DA-02 | CU-07 | Alerta visible para el ciudadano autorizado. |
| HU-12 | ACT-02 | RF-16 | RNF-04 | AC-01, AC-04 | RC-03, RC-04 | DA-02, DA-03 | CU-08 | Valor revisado, fuente, confianza, versión y operador. |
| HU-13 | ACT-01 | RF-01 | RNF-02 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-01 | Alta y recuperación con verificación auditable. |
| HU-14 | ACT-02 | RF-17 | RNF-02 | AC-01, AC-04 | RC-03 | DA-02 | CU-03, CU-08 | Bloqueo de clave exacta y decisión auditada para coincidencia distinta. |
