# 03. Requisitos Funcionales - MuniHuamanga

| ID | Modulo | Descripcion | Prioridad | Actores | Atributos / restricciones | Casos de uso |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| RF-01 | Autenticacion | Permitir autoregistro, inicio de sesion, recuperacion de contraseña y baja logica mediante DNI/CE y contraseña. | Alta | ACT-01, ACT-04 | AC-01, RC-01, RC-04 | CU-01 |
| RF-02 | Buscador | Localizar actas de nacimiento, matrimonio y defuncion mediante criterios autorizados. | Alta | ACT-01, ACT-02 | AC-02, AC-03 | CU-01 |
| RF-03 | Tramites | Gestionar el ciclo Borrador, Pendiente de Pago, En Revision, Subsanacion, Firmado y Entregado. | Alta | ACT-01, ACT-02 | AC-01, AC-03 | CU-01 |
| RF-04 | Pagos | Integrarse con SAT mediante servicios interoperables para validar y conciliar transacciones. | Alta | ACT-01, ACT-05 | AC-01, AC-03, RC-02 | CU-02 |
| RF-05 | Validacion | Permitir al operador revisar documentos y registrar observaciones detalladas. | Alta | ACT-02 | AC-01, AC-04 | CU-03 |
| RF-06 | Firma Digital | Ofrecer firma mediante certificado PKI para el Registrador Civil. | Alta | ACT-03, ACT-07 | AC-01, AC-04, RC-04 | CU-04 |
| RF-07 | Descarga / QR | Generar PDF/A firmado con codigo QR de verificacion publica. | Alta | ACT-01, ACT-03 | AC-01, AC-03, RC-04 | CU-04 |
| RF-08 | Reportes | Consultar reportes operativos de volumen, estados, pagos y tiempos por periodo y tipo de acta. | Media | ACT-02, ACT-04 | AC-02, AC-04, RC-03 | CU-05 |
| RF-09 | Indicadores | Presentar indicadores con periodo, filtros y reglas de calculo identificados. | Media | ACT-02, ACT-04 | AC-02, AC-04, DA-02 | CU-05 |
| RF-10 | Exportacion | Exportar resultados filtrados y registrar usuario, fecha, reporte y filtros aplicados. | Media | ACT-02, ACT-04 | AC-01, AC-04, RC-03 | CU-05 |
| RF-11 | Autenticacion estandar | Validar cuenta, credenciales, sesion y estado de usuario antes de operaciones protegidas. | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | AC-01, RC-04 | CU-06 |
| RF-12 | Autorizacion por roles | Permitir operaciones segun roles configurados, denegando acciones no asignadas. | Alta | ACT-02, ACT-03, ACT-04 | AC-01, AC-04, RC-04 | CU-06 |
| RF-13 | Auditoria basica | Registrar autenticacion, cambios de estado, accesos a actas y decisiones con actor, fecha, recurso y resultado. | Alta | ACT-04 | AC-01, AC-04, RC-03, RC-04 | CU-06 |
| RF-14 | Subsanacion | Permitir observaciones, evidencias requeridas, plazo y respuesta versionada. | Alta | ACT-01, ACT-02 | AC-01, AC-04, RC-04 | CU-07 |
| RF-15 | Alertas en pantalla | Mostrar alertas de estado y acciones requeridas dentro de la plataforma, conservando el estado si el ciudadano no las consulta. | Media | ACT-01, ACT-02, ACT-04 | AC-01, AC-03, AC-04 | CU-07 |
| RF-16 | OCR con Azure Functions | Enviar actas digitalizadas a Azure Functions para extraer campos configurados, mostrar confianza y exigir validacion humana antes de confirmar datos. | Media | ACT-02, ACT-04 | AC-01, AC-04, RC-04 | CU-08 |
| RF-17 | Prevencion de duplicidad | Impedir duplicados exactos mediante indice unico `(TipoActa, NumeroActa, Anio)` y alertar coincidencias de titulares/DNI antes de confirmar un acta. | Alta | ACT-02, ACT-04 | AC-01, AC-04, RC-03 | CU-03, CU-08 |
