# 02. Historias de Usuario - MuniHuamanga

| ID | Actor | Quiero | Para | Criterio de aceptacion principal | Referencias |
| :--- | :--- | :--- | :--- | :--- | :--- |
| HU-01 | ACT-01 | Buscar actas por DNI, nombres, fecha o codigo. | Confirmar la existencia del documento antes de pagar. | Se muestran coincidencias de nacimiento, matrimonio o defuncion autorizadas. | RF-02, RNF-01, CU-01 |
| HU-02 | ACT-01 | Solicitar una copia certificada e ingresar datos de entrega. | Iniciar el tramite remoto. | Se genera un expediente unico en estado Pendiente de Pago. | RF-03, RC-04, CU-01 |
| HU-03 | ACT-01 | Pagar la tasa administrativa mediante la pasarela integrada. | Completar el requisito financiero. | El pago confirmado cambia el expediente a En Revision. | RF-04, RNF-02, CU-02 |
| HU-04 | ACT-02 | Revisar solicitudes pagadas y cotejar el acta digitalizada. | Verificar la conformidad legal. | Se aprueba para firma o se rechaza con observacion fundamentada. | RF-05, RNF-02, CU-03 |
| HU-05 | ACT-03 | Firmar digitalmente la partida aprobada. | Dar validez legal a la copia electronica. | La firma PKI resulta valida conforme a la normativa aplicable. | RF-06, RC-04, CU-04 |
| HU-06 | ACT-01 | Descargar el PDF firmado con codigo QR. | Presentarlo y verificar su autenticidad. | El QR valida la autenticidad publica del documento. | RF-07, RNF-03, CU-04 |
| HU-07 | ACT-02 | Consultar reportes e indicadores filtrados por periodo, estado y tipo de acta. | Supervisar la operacion del Registro Civil. | El reporte muestra filtros, periodo y reglas de calculo; la consulta queda auditada. | RF-08, RF-09, RF-10, RNF-01, RNF-02, CU-05 |
| HU-08 | ACT-04 | Administrar roles y revisar eventos basicos de acceso. | Mantener permisos adecuados y trazabilidad operativa. | Las operaciones protegidas validan el rol y registran el resultado. | RF-11, RF-12, RF-13, RNF-02, CU-06 |
| HU-09 | ACT-02 | Solicitar subsanacion de un expediente con observaciones y plazo. | Permitir corregir inconsistencias sin reiniciar el tramite. | El expediente pasa a subsanacion y muestra una alerta en pantalla al ciudadano. | RF-14, RF-15, RNF-02, CU-07 |
| HU-10 | ACT-01 | Presentar correcciones y evidencias solicitadas dentro del plazo. | Continuar el tramite con informacion completa. | La entrega queda versionada y vuelve a revision. | RF-14, RF-15, RNF-02, CU-07 |
| HU-11 | ACT-01 | Ver alertas en pantalla sobre cambios de estado y acciones requeridas. | Conocer el siguiente paso del tramite. | La alerta se muestra al iniciar sesion sin depender de canales externos. | RF-15, RNF-02, CU-07 |
| HU-12 | ACT-02 | Revisar y corregir los campos extraidos por OCR de un acta digitalizada. | Acelerar la captura sin convertir una prediccion en dato oficial. | Se muestran confianza y fuente, y se conserva la correccion y el revisor. | RF-16, RNF-04, CU-08 |
| HU-13 | ACT-01 | Autoregistrarme y recuperar mi contraseña. | Crear y recuperar el acceso a la plataforma sin asistencia presencial. | El registro valida los datos requeridos y la recuperacion usa un flujo seguro y auditable. | RF-01, RNF-02, CU-01 |
