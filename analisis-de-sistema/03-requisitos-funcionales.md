# 03. Requisitos Funcionales - MuniHuamanga

| ID | Modulo | Descripcion | Prioridad | Actores | Atributos / restricciones | Casos de uso |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| RF-01 | Autenticacion | Permitir registro, inicio de sesion, recuperacion y baja logica de cuentas mediante DNI/CE y contrasena. | Alta | ACT-01, ACT-04 | AC-01, RC-01, RC-04 | - |
| RF-02 | Buscador | Localizar actas mediante busqueda indexada por multiples criterios de filtrado. | Alta | ACT-01 | AC-02, AC-03 | CU-01 |
| RF-03 | Tramites | Gestionar el ciclo Borrador, Pendiente de Pago, En Revision, Firmado y Entregado. | Alta | ACT-01, ACT-02 | AC-01, AC-03 | CU-01 |
| RF-04 | Pagos | Integrarse con SAT mediante servicios seguros o webhooks para validar y conciliar transacciones. | Alta | ACT-01, ACT-05 | AC-01, AC-03, RC-02 | CU-02 |
| RF-05 | Validacion | Permitir al operador adjuntar observaciones detalladas al denegar o solicitar subsanacion. | Media | ACT-02 | AC-01, AC-04 | CU-03 |
| RF-06 | Firma Digital | Ofrecer firma individual o en lote mediante certificado PKI para el Registrador Civil. | Alta | ACT-03 | AC-01, AC-04, RC-04 | CU-04 |
| RF-07 | Descarga / QR | Generar PDF dinamico con sello de agua y codigo QR unico de verificacion publica. | Alta | ACT-01, ACT-03 | AC-01, AC-03, RC-04 | CU-04 |
| RF-08 | Reportes | Consultar reportes operativos de volumen, estados, pagos, tiempos de atencion y entregas con filtros por periodo y tipo de tramite. | Alta | ACT-02, ACT-04 | AC-02, AC-04, RC-03 | CU-05 |
| RF-09 | Analitica | Presentar indicadores de gestion con alcance, periodo, filtros y reglas de calculo explicitamente identificados. | Media | ACT-02, ACT-04 | AC-02, AC-04, DA-02 | CU-05 |
| RF-10 | Exportacion | Permitir exportar resultados filtrados de reportes a un archivo y registrar usuario, fecha, reporte y filtros aplicados. | Media | ACT-02, ACT-04 | AC-01, AC-04, RC-03 | CU-05 |
| RF-11 | Seguridad Zero Trust | Revalidar identidad, rol, sesion, contexto de dispositivo o red y recurso solicitado antes de operaciones protegidas. | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | AC-01, RC-04 | CU-06 |
| RF-12 | Autorizacion | Aplicar minimo privilegio a usuarios y servicios, denegando operaciones fuera del rol o alcance asignado. | Alta | ACT-02, ACT-03, ACT-04 | AC-01, AC-04, RC-04 | CU-06 |
| RF-13 | Auditoria de Seguridad | Registrar decisiones de autenticacion, autorizacion, politicas y sesiones con actor, recurso, resultado, fecha y correlacion. | Alta | ACT-04 | AC-01, AC-04, RC-03, RC-04 | CU-06 |
| RF-14 | Subsanacion | Permitir solicitar correcciones de un expediente indicando observaciones, evidencias requeridas y plazo de respuesta. | Alta | ACT-01, ACT-02 | AC-01, AC-04, RC-04 | CU-07 |
| RF-15 | Notificaciones | Enviar notificaciones de estado y acciones por canales configurados, registrando intentos, entregas y fallos. | Media | ACT-01, ACT-02, ACT-04 | AC-01, AC-03, AC-04 | CU-07 |
| RF-16 | OCR con IA | Extraer campos configurados de actas digitalizadas mediante OCR asistido, mostrando confianza y exigiendo validacion humana antes de confirmar datos. | Media | ACT-02, ACT-04 | AC-01, AC-04, RC-04 | CU-08 |
