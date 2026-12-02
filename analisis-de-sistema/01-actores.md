# 01. Actores del Sistema - MuniHuamanga

| ID | Actor | Tipo | Descripcion | Acciones principales |
| :--- | :--- | :--- | :--- | :--- |
| ACT-01 | Ciudadano / Solicitante | Principal | Persona que solicita copias certificadas de actas de nacimiento, matrimonio o defuncion. | Autoregistro, recuperacion de contraseña, busqueda, solicitud, pago, subsanacion y descarga. |
| ACT-02 | Operador de Mesa de Partes / Registro Civil | Principal | Funcionario que digitaliza actas físicas de matrimonio y defunción y revisa documentos autorizados según CU-08. | Validación de expedientes, carga de imágenes, revisión de OCR, observaciones y reportes. |
| ACT-03 | Registrador Civil | Principal | Funcionario con facultades legales para aprobar y firmar copias certificadas. | Firma digital PKI y autorizacion de entrega. |
| ACT-04 | Administrador del Sistema | Soporte | Personal autorizado para administrar cuentas, roles, auditoria basica y respaldos. | Gestion de usuarios, roles, soporte y revision de eventos. |
| ACT-05 | Pasarela de Pagos SAT | Frontera interoperable tercerizada | Servicio externo municipal que procesa y confirma tasas administrativas. | Ordenes, confirmaciones y conciliacion de pagos mediante contrato de integracion. |
| ACT-06 | RENIEC | Frontera interoperable tercerizada | Servicio externo de validacion de identidad y datos minimos. | Consultas autorizadas y respuestas correlacionadas. |
| ACT-07 | Servicio de Firma Digital | Frontera interoperable tercerizada | Servicio PKI externo que firma o valida documentos aprobados. | Firma, validacion de certificado y estado de operacion. |
| ACT-08 | Verificador público | Externo | Persona con una referencia QR de una copia certificada. | Consultar el resultado público de verificación según SEG-11. |
