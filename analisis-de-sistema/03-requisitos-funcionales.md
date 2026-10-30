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
