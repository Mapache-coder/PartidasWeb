# Requisitos Funcionales (RF) - MuniHuamanga

| ID | Módulo | Descripción | Prioridad | Actores | Atributos / restricciones |
| :--- | :--- | :--- | :--- | :--- | :--- |
| RF-01 | Autenticación | Permitir registro, inicio de sesión y recuperación para ciudadanos mediante DNI/CE y contraseña, además de baja lógica de cuentas. | Alta | ACT-01, ACT-04 | AC-01, RC-01, RC-04 |
| RF-02 | Buscador | Localizar actas mediante búsqueda indexada por múltiples criterios de filtrado. | Alta | ACT-01 | AC-02, AC-03 |
| RF-03 | Trámites | Gestionar el ciclo Borrador, Pendiente de Pago, En Revisión, Firmado y Entregado. | Alta | ACT-01, ACT-02 | AC-01, AC-03 |
| RF-04 | Pagos | Integrarse con SAT mediante servicios seguros o webhooks para validar y conciliar transacciones. | Alta | ACT-01, ACT-05 | AC-01, AC-03, RC-02 |
| RF-05 | Validación | Permitir al operador adjuntar observaciones detalladas al denegar o solicitar subsanación. | Media | ACT-02 | AC-01, AC-04 |
| RF-06 | Firma Digital | Ofrecer firma individual o en lote mediante certificado PKI para el Registrador Civil. | Alta | ACT-03 | AC-01, AC-04, RC-04 |
| RF-07 | Descarga / QR | Generar PDF dinámico con sello de agua y código QR único de verificación pública. | Alta | ACT-01, ACT-03 | AC-01, AC-03, RC-04 |
